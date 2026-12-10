using System;
using System.Collections.Generic;
using System.Linq;
using Naninovel;
using Naninovel.Commands;
using UnityEngine;
using Vortex.NaniExtensions.Core;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Синхронное снятие позиции идущей цепочки при сохранении (2.2 п.3): позиция (выбор или якорь реплики), выбранные
    /// варианты открытых блоков, стек <c>@gosub</c>, сцена. Любое сомнение — отказ с причиной: снимок не пишется.
    /// </summary>
    internal static class NaniSavePositionCapture
    {
        /// <summary>Снятые данные позиции — промежуточный результат для записи снимка</summary>
        internal sealed class Captured
        {
            public string ScriptPath;
            public string AnchorKey = string.Empty;
            public bool AnchorIsSaveMeta;
            public int LineIndex = -1;
            public readonly List<string> VisibleChoiceIds = new();
            public readonly List<NaniSavePickedChoice> PickedChoices = new();
            public readonly List<NaniSaveGosubReturn> GosubReturns = new();
            public string SceneStateJson;
        }

        internal static bool TryCapture(out Captured captured, out string error)
        {
            captured = new Captured();
            var player = NaniWrapper.ScriptPlayer;
            var playlist = player.Playlist;
            if (player.PlayedScript == null || playlist == null || playlist.Count == 0)
            {
                error = "нет проигрываемого сценария";
                return false;
            }

            captured.ScriptPath = playlist.ScriptPath;
            if (!TryCapturePosition(playlist, captured, out var anchorIndex, out error)
                || !TryCapturePicked(playlist, anchorIndex, captured, out error)
                || !TryCaptureGosubs(player, captured, out error))
                return false;

            captured.LineIndex = playlist[anchorIndex].PlaybackSpot.LineIndex;
            captured.SceneStateJson = CaptureScene();
            return true;
        }

        // Видимый выбор приоритетнее реплики: у каждого варианта — первичный id, все — один набор
        private static bool TryCapturePosition(ScriptPlaylist playlist, Captured captured, out int anchorIndex,
            out string error)
        {
            anchorIndex = -1;
            var visible = VisibleChoices();
            if (visible.Count > 0)
            {
                foreach (var choice in visible)
                {
                    var spot = choice.HostedAt;
                    if (!string.Equals(spot.ScriptPath, playlist.ScriptPath, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "вариант выбора из другого сценария";
                        return false;
                    }

                    var index = playlist.IndexOf(spot);
                    var id = index < 0 ? null : NaniSaveScriptRules.GetPrimaryStableId(playlist[index]);
                    if (id == null || playlist[index] is not AddChoice
                                   || !NaniSaveScriptRules.TryGetChoiceSet(playlist, index, out var first, out _, out _)
                                   || anchorIndex >= 0 && first != anchorIndex)
                    {
                        error = "вариант выбора без стабильного id или не из одного набора";
                        return false;
                    }

                    anchorIndex = first;
                    captured.VisibleChoiceIds.Add(id);
                }

                error = null;
                return true;
            }

            if (!NaniSaveAnchorTracker.TryGetFresh(out var last))
            {
                error = "нет свежей команды реплики";
                return false;
            }

            var lastIndex = playlist.IndexOf(last);
            anchorIndex = lastIndex < 0 ? -1 : NaniSavePositionLocator.FindLineAnchor(playlist, lastIndex);
            if (anchorIndex < 0
                || !NaniSavePositionLocator.TryGetAnchor(playlist[anchorIndex], out var key, out var isSaveMeta))
            {
                error = "у текущей реплики нет стабильного id или метки meta:SAVE";
                return false;
            }

            captured.AnchorKey = key;
            captured.AnchorIsSaveMeta = isSaveMeta;
            error = null;
            return true;
        }

        private static List<ChoiceState> VisibleChoices()
        {
            var manager = NaniWrapper.ChoiceHandlerManager;
            var result = new List<ChoiceState>();
            foreach (var actor in manager.Actors)
                if (manager.GetActorState(actor.Id).Visible)
                    result.AddRange(actor.Choices);
            return result;
        }

        private static bool TryCapturePicked(ScriptPlaylist playlist, int anchorIndex, Captured captured,
            out string error)
        {
            error = null;
            var hosts = NaniSavePositionLocator.FindOpenChoiceHosts(playlist, anchorIndex);
            if (hosts.Count == 0)
                return true;

            var map = new GameStateMap();
            ((IStatefulService<GameStateMap>)NaniWrapper.ChoiceHandlerManager).SaveServiceState(map);
            var picked = map.GetState<ChoiceHandlerManager.GameState>()?.PickedChoices
                         ?? new ChoiceHandlerManager.PickedChoice[0];
            foreach (var host in hosts)
            {
                var id = NaniSaveScriptRules.GetPrimaryStableId(playlist[host]);
                var hostSpot = playlist[host].PlaybackSpot;
                var entries = picked.Where(p => p.HostedAt == hostSpot).ToArray();
                if (id == null || entries.Length != 1)
                {
                    error = "выбранный вариант открытого блока не найден или без стабильного id";
                    return false;
                }

                captured.PickedChoices.Add(new NaniSavePickedChoice
                {
                    ChoiceId = id,
                    ContinueLineIndex = entries[0].PickedAt.LineIndex,
                });
            }

            return true;
        }

        // Стек перечисляется с вершины — разворачиваем в «от дна к вершине». Цель каждого уровня сверяется так же, как
        // при загрузке (TryResolveGosubs): иначе в сейв попал бы снимок, который загрузка заведомо не подтвердит
        private static bool TryCaptureGosubs(IScriptPlayer player, Captured captured, out string error)
        {
            error = null;
            var spots = player.GosubReturnSpots.ToArray();
            Array.Reverse(spots);
            var loader = Engine.GetServiceOrErr<IScriptManager>().ScriptLoader;
            for (var i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                var playlist = loader.GetLoaded(spot.ScriptPath)?.Object?.Playlist;
                var gosubIndex = playlist == null ? -1 : NaniSavePositionLocator.GosubBeforeReturn(playlist, spot);
                if (gosubIndex < 0)
                {
                    error = "уровень @gosub вне модели (не загружен, вложенный, из выбора или динамический)";
                    return false;
                }

                var gosub = (Gosub)playlist[gosubIndex];
                var nextScript = i + 1 < spots.Length ? spots[i + 1].ScriptPath : captured.ScriptPath;
                if (!NaniSavePositionLocator.TargetsScript(gosub, spot.ScriptPath, nextScript))
                {
                    error = $"цель @gosub уровня {i} не ведёт в «{nextScript}» (точка возврата не от текущего вызова)";
                    return false;
                }

                NaniSavePositionLocator.GetTarget(gosub, out var script, out var label);
                var anchorIndex = NaniSavePositionLocator.FindAnchorAbove(playlist, gosubIndex);
                var anchor = new NaniSaveAnchor();
                if (anchorIndex >= 0 && NaniSavePositionLocator.TryGetAnchor(playlist[anchorIndex], out var key,
                        out var isSaveMeta))
                {
                    anchor.Key = key;
                    anchor.IsSaveMeta = isSaveMeta;
                }

                captured.GosubReturns.Add(new NaniSaveGosubReturn
                {
                    GosubScriptPath = spot.ScriptPath,
                    GosubLineIndex = gosub.PlaybackSpot.LineIndex,
                    GosubInlineIndex = gosub.PlaybackSpot.InlineIndex,
                    TargetScriptPath = script,
                    TargetLabel = label,
                    Anchor = anchor,
                });
            }

            return true;
        }

        /// <summary>
        /// Сцена — состояние фонов, персонажей, принтеров (без текста), звука (без голоса) и камеры одной картой
        /// Naninovel в JSON
        /// </summary>
        private static string CaptureScene()
        {
            var map = new GameStateMap();
            foreach (var service in SceneServices())
                service.SaveServiceState(map);

            var printers = map.GetState<ActorManager<ITextPrinterActor, TextPrinterState, TextPrinterMetadata,
                TextPrintersConfiguration>.GameState>();
            if (printers != null)
            {
                foreach (var printer in printers.ActorsMap.Values)
                    printer.Messages.Clear();
                map.SetState(printers);
            }

            return JsonUtility.ToJson(map);
        }

        /// <summary>Сервисы сцены в порядке применения (персонажи — раньше принтеров)</summary>
        internal static IEnumerable<IStatefulService<GameStateMap>> SceneServices()
        {
            yield return NaniWrapper.BackgroundManager;
            yield return NaniWrapper.CharacterManager;
            yield return NaniWrapper.TextPrinterManager;
            if (NaniWrapper.AudioManager is IStatefulService<GameStateMap> audio)
                yield return audio;
            if (Engine.GetService<ICameraManager>() is IStatefulService<GameStateMap> camera)
                yield return camera;
        }
    }
}
