using System;
using System.Collections.Generic;
using Naninovel;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Core.GameCore;
using UniTask = Cysharp.Threading.Tasks.UniTask;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Шов «применить снимок позиции к плееру» (2.5–2.6): загрузить сценарии, найти и подтвердить позицию, восстановить
    /// сцену, выбранные варианты, стек <c>@gosub</c> и состояние цепочки, играть с позиции. Позиция не подтвердилась —
    /// откат: корень цепочки с начала с переменными её старта. Вызывает координатор восстановления квестов и свой
    /// механизм запуска разработчика; шов квестов не знает.
    /// </summary>
    /// <remarks>
    /// Вызывающий держит шлюз запуска (<see cref="NaniWrapper.TryAcquireStartGate"/>) и передаёт копию снимка
    /// (<see cref="CopyCurrentSnapshot"/>): сейв между подготовкой и применением стирает общий снимок. Без исключения
    /// шлюз у вызывающего не остаётся. Исключение загрузки или проигрывания — fail-fast: уходит выше, шлюз остаётся
    /// занятым до границы сессии.
    /// </remarks>
    public static class NaniSavePositionSeam
    {
        /// <summary>Копия текущего снимка позиции из модели игры (вне модели — сейв её не тронет)</summary>
        public static NaniSaveSnapshotData CopyCurrentSnapshot() => GameController.Get<NaniSaveSnapshotData>().Copy();

        /// <summary>
        /// Применить снимок под билетом. <c>true</c> — проигрывание начато с сохранённой позиции (поднято
        /// <see cref="NaniWrapper.OnSceneRestored"/>). <c>false</c> — не применено: снимка нет (пустой корень — шлюз
        /// отпущен, ничего не проиграно, переменные не трогаются), проигран откат (корень с начала; в том числе для
        /// точки отката — снимка без позиции),
        /// или билет потерян на границе сессии, или <paramref name="beforePlay"/> вернул <c>false</c> (вето: ничего не
        /// проиграно, шлюз отпущен).
        /// </summary>
        /// <param name="ticket">Билет шлюза запуска вызывающего</param>
        /// <param name="snapshot">Копия снимка</param>
        /// <param name="beforePlay">Вызывается непосредственно перед проигрыванием (и перед откатом) в том же
        /// синхронном участке; <c>false</c> — вето. <c>null</c> — без проверки.</param>
        public static async Cysharp.Threading.Tasks.UniTask<bool> ApplyAsync(NaniStartTicket ticket,
            NaniSaveSnapshotData snapshot, Func<bool> beforePlay)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));
            if (!NaniWrapper.HoldsStartGate(ticket))
                return false;

            var root = snapshot.ChainRootScript;
            if (string.IsNullOrEmpty(root))
            {
                Debug.LogError("[NaniSavePosition] Шов: снимок без корня цепочки — применять нечего.");
                NaniWrapper.ReleaseStartGate(ticket);
                return false;
            }

            var startVariables = ToNaniVariables(snapshot.ChainStartVariables);
            var failure = Validate(snapshot, out var sceneMap);
            if (failure == null)
            {
                var gosubs = snapshot.GosubReturns ?? new List<NaniSaveGosubReturn>();
                var bottom = gosubs.Count > 0 ? gosubs[0]?.GosubScriptPath : snapshot.ScriptPath;
                if (!await NaniWrapper.LoadHeld(ticket, bottom))
                    return false;

                failure = TryPlan(snapshot, out var plan);
                if (failure == null)
                {
                    if (!await ClearPickedChoices() || !NaniWrapper.HoldsStartGate(ticket))
                        return false;
                    failure = PushPickedChoices(plan);
                    if (failure == null)
                    {
                        foreach (var service in NaniSavePositionCapture.SceneServices())
                        {
                            await service.LoadServiceState(sceneMap);
                            if (!NaniWrapper.HoldsStartGate(ticket))
                                return false;
                        }

                        var stack = NaniWrapper.ScriptPlayer.GosubReturnSpots;
                        stack.Clear();
                        foreach (var spot in plan.ReturnSpots)
                            NaniWrapper.ScriptPlayer.GosubReturnSpots.Push(spot);
                        NaniWrapper.SetChainState(ticket, root, true, snapshot.SourceQuestGuid,
                            snapshot.SourceWaitStopOrdinal, startVariables);
                        if (beforePlay != null && !beforePlay())
                            return Veto(ticket, snapshot, "проверка перед проигрыванием");
                        if (!NaniWrapper.HoldsStartGate(ticket))
                            return false;
                        NaniWrapper.PlayHeld(ticket, snapshot.ScriptPath, plan.Index, true);
                        return true;
                    }
                }
            }

            return await RollbackAsync(ticket, snapshot, startVariables, beforePlay, failure);
        }

        private sealed class Plan
        {
            public int Index;
            public ScriptPlaylist Playlist;
            public List<int> Hosts;
            public List<PlaybackSpot> ReturnSpots;
        }

        private static string Validate(NaniSaveSnapshotData snapshot, out GameStateMap sceneMap)
        {
            sceneMap = null;
            if (string.IsNullOrEmpty(snapshot.ScriptPath))
                return "нет сценария позиции";
            if (string.IsNullOrEmpty(snapshot.SceneStateJson))
                return "нет состояния сцены";
            if (!string.IsNullOrEmpty(snapshot.SourceQuestGuid) && snapshot.SourceWaitStopOrdinal < 0)
                return "квестовая цепочка без ловящей WaitStop";
            try
            {
                sceneMap = JsonUtility.FromJson<GameStateMap>(snapshot.SceneStateJson);
            }
            catch (Exception exception)
            {
                return $"состояние сцены не читается: {exception.Message}";
            }

            return sceneMap == null ? "состояние сцены не читается" : null;
        }

        private static string TryPlan(NaniSaveSnapshotData snapshot, out Plan plan)
        {
            plan = null;
            var loader = Engine.GetServiceOrErr<IScriptManager>().ScriptLoader;
            ScriptPlaylist GetLoaded(string path) =>
                string.IsNullOrEmpty(path) ? null : loader.GetLoaded(path)?.Object?.Playlist;

            var playlist = GetLoaded(snapshot.ScriptPath);
            if (playlist == null)
                return "сценарий позиции не загружен";

            int index;
            var choiceIds = snapshot.VisibleChoiceIds ?? new List<string>();
            if (choiceIds.Count > 0)
            {
                if (!NaniSavePositionLocator.TryFindChoiceSetStart(playlist, choiceIds, out index))
                    return "выбор не найден";
            }
            else
            {
                var anchor = snapshot.Anchor;
                if (anchor == null || !NaniSavePositionLocator.TryFindUnique(playlist, anchor.Key,
                        anchor.IsSaveMeta, out index))
                    return "якорь позиции не найден или найден больше одного раза";
            }

            var picked = snapshot.PickedChoices ?? new List<NaniSavePickedChoice>();
            if (!NaniSavePositionLocator.TryMatchPicked(playlist, index, picked, out var hosts, out var error))
                return error;
            if (!NaniSavePositionLocator.TryResolveGosubs(snapshot.GosubReturns ?? new List<NaniSaveGosubReturn>(),
                    snapshot.ScriptPath, GetLoaded, out var returnSpots, out error))
                return error;

            plan = new Plan { Index = index, Playlist = playlist, Hosts = hosts, ReturnSpots = returnSpots };
            return null;
        }

        // Точка продолжения каждого открытого блока — как её вычисляет Naninovel при выборе: команда после @stop
        // набора (во вложенном блоке — через выход из внешнего). Внешние — первыми: MoveAt внутреннего читает внешний
        private static string PushPickedChoices(Plan plan)
        {
            var manager = NaniWrapper.ChoiceHandlerManager;
            foreach (var host in plan.Hosts)
            {
                if (!NaniSaveScriptRules.TryGetChoiceSet(plan.Playlist, host, out _, out _, out var stop) || stop < 0)
                    return "у блока выбора нет @stop";
                int next;
                try
                {
                    next = plan.Playlist.MoveAt(stop);
                }
                catch (Exception exception)
                {
                    return $"точка продолжения не вычисляется: {exception.Message}";
                }

                if (next < 0 || next >= plan.Playlist.Count)
                    return "точка продолжения вне сценария";
                manager.PushPickedChoice(plan.Playlist[host].PlaybackSpot, plan.Playlist[next].PlaybackSpot);
            }

            return null;
        }

        // Выбранные варианты переживают сброс плеера — заменить их пустым набором можно только через состояние сервиса
        private static async Cysharp.Threading.Tasks.UniTask<bool> ClearPickedChoices()
        {
            var service = (IStatefulService<GameStateMap>)NaniWrapper.ChoiceHandlerManager;
            var map = new GameStateMap();
            service.SaveServiceState(map);
            var state = map.GetState<ChoiceHandlerManager.GameState>() ?? new ChoiceHandlerManager.GameState();
            state.PickedChoices = new ChoiceHandlerManager.PickedChoice[0];
            map.SetState(state);
            await service.LoadServiceState(map);
            return true;
        }

        // Откат 2.6 п.4: выборы и стек очищены, состояние цепочки и переменные — старта, корень с начала, без сцены
        private static async Cysharp.Threading.Tasks.UniTask<bool> RollbackAsync(NaniStartTicket ticket,
            NaniSaveSnapshotData snapshot, IReadOnlyList<CustomVariable> startVariables, Func<bool> beforePlay,
            string failure)
        {
            // Точка отката (позиция при сохранении не снималась) — законное состояние, не ошибка
            if (string.IsNullOrEmpty(snapshot.ScriptPath))
                Debug.LogWarning($"[NaniSavePosition] Сейв без позиции — цепочка «{snapshot.ChainRootScript}» с начала с переменными её старта.");
            else
                Debug.LogError($"[NaniSavePosition] Позиция не подтверждена ({failure}) — цепочка «{snapshot.ChainRootScript}» с начала.");
            if (!await ClearPickedChoices() || !NaniWrapper.HoldsStartGate(ticket))
                return false;
            NaniWrapper.ScriptPlayer.GosubReturnSpots.Clear();
            var root = snapshot.ChainRootScript;
            NaniWrapper.SetChainState(ticket, root, true, snapshot.SourceQuestGuid, snapshot.SourceWaitStopOrdinal,
                startVariables);
            NaniDataSaveController.ApplyChainStartVariables(snapshot.ChainStartVariables);
            if (!await NaniWrapper.LoadHeld(ticket, root))
                return false;
            if (beforePlay != null && !beforePlay())
                return Veto(ticket, snapshot, "проверка перед откатом");
            if (!NaniWrapper.HoldsStartGate(ticket))
                return false;
            NaniWrapper.PlayHeld(ticket, root, 0, false);
            return false;
        }

        // Вето вызывающего: ничего не играть — сцена убрана, стек и цепочка сброшены, переменные старта, шлюз отпущен
        private static bool Veto(NaniStartTicket ticket, NaniSaveSnapshotData snapshot, string where)
        {
            Debug.LogWarning($"[NaniSavePosition] Применение отменено вызывающим ({where}) — цепочка «{snapshot.ChainRootScript}» не запущена.");
            NaniWrapper.ResetNani();
            NaniWrapper.ScriptPlayer.GosubReturnSpots.Clear();
            NaniWrapper.SetChainState(ticket, null, false, null, -1, null);
            NaniDataSaveController.ApplyChainStartVariables(snapshot.ChainStartVariables);
            NaniWrapper.ReleaseStartGate(ticket);
            return false;
        }

        private static IReadOnlyList<CustomVariable> ToNaniVariables(IReadOnlyList<NaniSaveVariable> saved)
        {
            var result = new List<CustomVariable>();
            if (saved != null)
                foreach (var entry in saved)
                    if (NaniSaveVariableConverter.TryToNani(entry, out var variable))
                        result.Add(variable);
            return result;
        }
    }
}
