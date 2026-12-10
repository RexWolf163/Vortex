using System;
using System.Collections.Generic;
using Naninovel;
using Naninovel.Commands;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Поиск и сверка позиции в сценарии — одно правило для снятия при сохранении и для поиска при загрузке. Чистые
    /// функции над командами плейлиста поверх <see cref="NaniSaveScriptRules"/>: без сервисов и состояния.
    /// </summary>
    internal static class NaniSavePositionLocator
    {
        /// <summary>Якорь команды: первичный стабильный id, иначе метка вёрстки <c>meta:SAVE</c></summary>
        internal static bool TryGetAnchor(Command command, out string key, out bool isSaveMeta)
        {
            var id = NaniSaveScriptRules.GetPrimaryStableId(command);
            if (id != null)
            {
                key = id;
                isSaveMeta = false;
                return true;
            }

            if (NaniSaveScriptRules.ReadSaveLabel(command, out var label) == NaniSaveMetaLabelState.Label)
            {
                key = label;
                isSaveMeta = true;
                return true;
            }

            key = null;
            isSaveMeta = false;
            return false;
        }

        /// <summary>
        /// Дописывающая команда (продолжение текста той же реплики) — якорем быть не может: восстановленный принтер
        /// пуст, и игрок увидел бы только хвост реплики. Динамический признак дописывания — считается дописывающей.
        /// </summary>
        internal static bool IsAppending(Command command) =>
            command is AppendText
            || command is PrintText print && print.Append != null && print.Append.HasValue
            && (print.Append.DynamicValue || print.Append.Value);

        /// <summary>
        /// Якорь реплики: от команды <paramref name="index"/> назад в пределах её строки — первая не дописывающая
        /// команда с якорем. Нет — −1 (через строки назад не идём: повторились бы команды других строк).
        /// </summary>
        internal static int FindLineAnchor(IReadOnlyList<Command> commands, int index)
        {
            var line = commands[index].PlaybackSpot.LineIndex;
            for (var k = index; k >= 0 && commands[k].PlaybackSpot.LineIndex == line; k--)
                if (!IsAppending(commands[k]) && TryGetAnchor(commands[k], out _, out _))
                    return k;
            return -1;
        }

        /// <summary>Ближайшая выше <paramref name="index"/> команда с якорем; нет — −1</summary>
        internal static int FindAnchorAbove(IReadOnlyList<Command> commands, int index)
        {
            for (var k = index - 1; k >= 0; k--)
                if (TryGetAnchor(commands[k], out _, out _))
                    return k;
            return -1;
        }

        /// <summary>
        /// Хосты-<c>@choice</c> открытых блоков выбора, внутри которых стоит команда <paramref name="index"/>, — от
        /// внешнего к внутреннему (вверх по уменьшению отступа; хосты других видов пропускаются)
        /// </summary>
        internal static List<int> FindOpenChoiceHosts(IReadOnlyList<Command> commands, int index)
        {
            var hosts = new List<int>();
            var level = commands[index].Indent;
            for (var k = index - 1; k >= 0 && level > 0; k--)
            {
                if (commands[k].Indent >= level)
                    continue;
                level = commands[k].Indent;
                if (commands[k] is AddChoice)
                    hosts.Insert(0, k);
            }

            return hosts;
        }

        /// <summary>Команда с якорем (<paramref name="key"/>, вид) встречается ровно один раз — её индекс</summary>
        internal static bool TryFindUnique(IReadOnlyList<Command> commands, string key, bool isSaveMeta,
            out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(key))
                return false;
            for (var k = 0; k < commands.Count; k++)
            {
                if (!TryGetAnchor(commands[k], out var found, out var foundIsMeta) || foundIsMeta != isSaveMeta
                    || !string.Equals(found, key, StringComparison.Ordinal))
                    continue;
                if (index >= 0)
                {
                    index = -1;
                    return false;
                }

                index = k;
            }

            return index >= 0;
        }

        /// <summary>
        /// Начало набора выбора по первому найденному (ровно один раз) id видимого варианта; варианты, которых нет в
        /// сценарии, не мешают
        /// </summary>
        internal static bool TryFindChoiceSetStart(IReadOnlyList<Command> commands, IReadOnlyList<string> ids,
            out int firstIndex)
        {
            firstIndex = -1;
            foreach (var id in ids)
            {
                if (!TryFindUnique(commands, id, false, out var index) || commands[index] is not AddChoice)
                    continue;
                return NaniSaveScriptRules.TryGetChoiceSet(commands, index, out firstIndex, out _, out _);
            }

            return false;
        }

        /// <summary>
        /// Хосты открытых блоков выбора позиции взаимно однозначно совпадают с сохранёнными выбранными вариантами —
        /// индексы хостов от внешнего к внутреннему
        /// </summary>
        internal static bool TryMatchPicked(IReadOnlyList<Command> commands, int position,
            IReadOnlyList<NaniSavePickedChoice> picked, out List<int> hosts, out string error)
        {
            hosts = FindOpenChoiceHosts(commands, position);
            error = null;
            if (hosts.Count != picked.Count)
            {
                error = $"открытых блоков выбора {hosts.Count}, сохранено {picked.Count}";
                return false;
            }

            foreach (var host in hosts)
            {
                var id = NaniSaveScriptRules.GetPrimaryStableId(commands[host]);
                var matches = 0;
                foreach (var entry in picked)
                    if (entry != null && string.Equals(entry.ChoiceId, id, StringComparison.Ordinal))
                        matches++;
                if (id != null && matches == 1)
                    continue;
                error = $"выбранный вариант «{id}» не подтверждён";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Уровни стека <c>@gosub</c> (от дна к вершине) подтверждены по текущим сценариям — точки возврата. Уровень:
        /// по сохранённой позиции стоит <c>@gosub</c> с той же целью; иначе от якоря выше него вниз первый
        /// <c>@gosub</c> с той же целью; цель уровня ведёт в сценарий следующего уровня (верхнего — в сценарий позиции).
        /// </summary>
        internal static bool TryResolveGosubs(IReadOnlyList<NaniSaveGosubReturn> levels, string topScriptPath,
            Func<string, ScriptPlaylist> getLoaded, out List<PlaybackSpot> returnSpots, out string error)
        {
            returnSpots = new List<PlaybackSpot>();
            error = null;
            for (var i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                var playlist = level == null ? null : getLoaded(level.GosubScriptPath);
                if (playlist == null)
                {
                    error = $"сценарий возврата уровня {i} не загружен";
                    return false;
                }

                var nextScript = i + 1 < levels.Count ? levels[i + 1]?.GosubScriptPath : topScriptPath;
                var index = FindGosub(playlist, level);
                if (index < 0 || !TargetsScript((Gosub)playlist[index], level.GosubScriptPath, nextScript))
                {
                    error = $"@gosub уровня {i} не подтверждён";
                    return false;
                }

                var returnIndex = playlist.MoveAt(index);
                if (returnIndex < 0 || returnIndex >= playlist.Count)
                {
                    error = $"нет точки возврата уровня {i}";
                    return false;
                }

                returnSpots.Add(playlist[returnIndex].PlaybackSpot);
            }

            return true;
        }

        /// <summary>
        /// Команда <c>@gosub</c> уровня снимка (2.2): <c>@gosub</c> на уровне 0 сразу перед точкой возврата, цель
        /// задана статически. Иначе — <c>-1</c> (вне модели)
        /// </summary>
        internal static int GosubBeforeReturn(ScriptPlaylist playlist, PlaybackSpot returnSpot)
        {
            var returnIndex = playlist.IndexOf(returnSpot);
            if (returnIndex <= 0 || playlist[returnIndex - 1] is not Gosub gosub || gosub.Indent != 0
                || playlist.MoveAt(returnIndex - 1) != returnIndex || !IsStatic(gosub))
                return -1;
            return returnIndex - 1;
        }

        /// <summary>Цель <c>@gosub</c> как записана в команде: сценарий (пусто — тот же) и метка</summary>
        internal static void GetTarget(Gosub gosub, out string script, out string label)
        {
            script = gosub.Path.Name ?? string.Empty;
            label = (string)gosub.Path.NamedValue ?? string.Empty;
        }

        // Шаг (1): @gosub на сохранённой строке с той же целью и тем же ближайшим якорем выше (пустой — якорей выше нет);
        // шаг (2): от уникального якоря (пустой — от начала сценария) вниз первый @gosub с той же целью. Якорь, найденный
        // не ровно один раз, отменяет оба шага
        private static int FindGosub(ScriptPlaylist playlist, NaniSaveGosubReturn level)
        {
            var anchorIndex = -1;
            var anchor = level.Anchor;
            if (anchor != null && !string.IsNullOrEmpty(anchor.Key)
                               && !TryFindUnique(playlist, anchor.Key, anchor.IsSaveMeta, out anchorIndex))
                return -1;

            var stored = playlist.GetCommandByLine(level.GosubLineIndex, level.GosubInlineIndex);
            if (stored != null && Matches(stored, level))
            {
                var index = playlist.IndexOf(stored.PlaybackSpot);
                if (FindAnchorAbove(playlist, index) == anchorIndex)
                    return index;
            }

            for (var k = anchorIndex + 1; k < playlist.Count; k++)
                if (Matches(playlist[k], level))
                    return k;
            return -1;
        }

        // Цель сверяется как у Naninovel: сценарий без учёта регистра, метка — с учётом; динамическая — расхождение
        private static bool Matches(Command command, NaniSaveGosubReturn level)
        {
            if (command is not Gosub gosub || gosub.Indent != 0 || !IsStatic(gosub))
                return false;
            GetTarget(gosub, out var script, out var label);
            return string.Equals(script, level.TargetScriptPath ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(label, level.TargetLabel ?? string.Empty, StringComparison.Ordinal);
        }

        /// <summary>
        /// Цель <c>@gosub</c> из сценария <paramref name="ownScript"/> ведёт в <paramref name="nextScript"/>: сценарий
        /// следующего уровня стека или, для верхнего, сценарий позиции (пустая цель — тот же сценарий)
        /// </summary>
        internal static bool TargetsScript(Gosub gosub, string ownScript, string nextScript)
        {
            GetTarget(gosub, out var script, out _);
            var target = script.Length == 0 ? ownScript : script;
            return string.Equals(target, nextScript, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsStatic(Gosub gosub) => gosub.Path != null && gosub.Path.HasValue && !gosub.Path.DynamicValue;
    }
}
