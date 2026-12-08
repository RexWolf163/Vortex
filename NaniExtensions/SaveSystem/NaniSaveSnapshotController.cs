using System;
using System.Collections.Generic;
using System.Linq;
using Naninovel;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Единственная точка записи снимка позиции (<see cref="NaniSaveSnapshotData"/>): целостные операции «стереть» и
    /// «записать». Когда писать и когда стирать, решает вызывающий; снятия данных из Naninovel здесь нет.
    /// </summary>
    /// <remarks>
    /// Порядок записи держит признак «снимок есть» (<see cref="NaniSaveSnapshotData.ChainRootScript"/>) честным: всё,
    /// что может бросить, выполняется до первого изменения; затем корень стирается, поля пишутся, корень — последним.
    /// Элементы и якоря копируются новыми экземплярами: сериализатор не допускает общих объектов в графе.
    /// </remarks>
    internal static class NaniSaveSnapshotController
    {
        /// <summary>Стереть снимок: сначала корень (снимка нет), затем умолчания всех полей</summary>
        internal static void Erase(this NaniSaveSnapshotData data)
        {
            data.ChainRootScript = string.Empty;
            data.SourceQuestGuid = string.Empty;
            data.SourceWaitStopOrdinal = -1;
            data.ScriptPath = string.Empty;
            data.Anchor = new NaniSaveAnchor();
            data.LineIndex = -1;
            data.VisibleChoiceIds = new List<string>();
            data.PickedChoices = new List<NaniSavePickedChoice>();
            data.GosubReturns = new List<NaniSaveGosubReturn>();
            data.SceneStateJson = string.Empty;
            data.ChainStartVariables = new List<NaniSaveVariable>();
        }

        /// <summary>
        /// Записать снимок целиком. <c>null</c>-строки становятся пустыми, <c>null</c>-элементы перечислений
        /// пропускаются; <c>null</c>-перечисление — <see cref="ArgumentNullException"/> до любых изменений.
        /// Вызывать с именованными аргументами.
        /// </summary>
        /// <remarks>
        /// Непустой <paramref name="sourceQuestGuid"/> с <paramref name="sourceWaitStopOrdinal"/> = −1 допустим только в
        /// точке отката (пустой <paramref name="scriptPath"/>): квестовая цепочка без ловящей <c>WaitStop</c> позицию не
        /// сохраняет, но переменные старта для отката пишутся. Со снятой позицией такую пару не передавать.
        /// </remarks>
        internal static void Write(this NaniSaveSnapshotData data, string sourceQuestGuid, int sourceWaitStopOrdinal,
            string scriptPath, string anchorKey, bool anchorIsSaveMeta, int lineIndex,
            IEnumerable<string> visibleChoiceIds, IEnumerable<NaniSavePickedChoice> pickedChoices,
            IEnumerable<NaniSaveGosubReturn> gosubReturns, string sceneStateJson,
            IEnumerable<CustomVariable> startVariables, string chainRootScript)
        {
            if (visibleChoiceIds == null) throw new ArgumentNullException(nameof(visibleChoiceIds));
            if (pickedChoices == null) throw new ArgumentNullException(nameof(pickedChoices));
            if (gosubReturns == null) throw new ArgumentNullException(nameof(gosubReturns));
            if (startVariables == null) throw new ArgumentNullException(nameof(startVariables));

            // Всё, что может бросить, — до первого изменения
            var choiceIds = visibleChoiceIds.Where(id => id != null).ToList();
            var picked = pickedChoices.Where(p => p != null).Select(CopyPicked).ToList();
            var gosubs = gosubReturns.Where(g => g != null).Select(CopyGosub).ToList();
            var variables = startVariables.Select(NaniSaveVariableConverter.ToSave).ToList();
            var anchor = new NaniSaveAnchor { Key = anchorKey ?? string.Empty, IsSaveMeta = anchorIsSaveMeta };

            data.ChainRootScript = string.Empty;
            data.SourceQuestGuid = sourceQuestGuid ?? string.Empty;
            data.SourceWaitStopOrdinal = sourceWaitStopOrdinal;
            data.ScriptPath = scriptPath ?? string.Empty;
            data.Anchor = anchor;
            data.LineIndex = lineIndex;
            data.VisibleChoiceIds = choiceIds;
            data.PickedChoices = picked;
            data.GosubReturns = gosubs;
            data.SceneStateJson = sceneStateJson ?? string.Empty;
            data.ChainStartVariables = variables;
            data.ChainRootScript = chainRootScript ?? string.Empty;
        }

        /// <summary>
        /// Глубокая копия снимка в новый экземпляр (вне модели игры): строки, якорь, списки и элементы — новыми
        /// экземплярами, <c>null</c>-элементы пропускаются, <c>null</c>-строки — пусто. Нужна вызывающему, чтобы сейв
        /// между подготовкой и применением не стёр общий снимок.
        /// </summary>
        internal static NaniSaveSnapshotData Copy(this NaniSaveSnapshotData source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var copy = new NaniSaveSnapshotData
            {
                SourceQuestGuid = source.SourceQuestGuid ?? string.Empty,
                SourceWaitStopOrdinal = source.SourceWaitStopOrdinal,
                ScriptPath = source.ScriptPath ?? string.Empty,
                Anchor = new NaniSaveAnchor
                {
                    Key = source.Anchor?.Key ?? string.Empty,
                    IsSaveMeta = source.Anchor != null && source.Anchor.IsSaveMeta,
                },
                LineIndex = source.LineIndex,
                VisibleChoiceIds = (source.VisibleChoiceIds ?? new List<string>()).Where(id => id != null).ToList(),
                PickedChoices = (source.PickedChoices ?? new List<NaniSavePickedChoice>()).Where(p => p != null)
                    .Select(CopyPicked).ToList(),
                GosubReturns = (source.GosubReturns ?? new List<NaniSaveGosubReturn>()).Where(g => g != null)
                    .Select(CopyGosub).ToList(),
                SceneStateJson = source.SceneStateJson ?? string.Empty,
                ChainStartVariables = (source.ChainStartVariables ?? new List<NaniSaveVariable>())
                    .Where(v => v != null).Select(CopyVariable).ToList(),
            };
            copy.ChainRootScript = source.ChainRootScript ?? string.Empty;
            return copy;
        }

        private static NaniSaveVariable CopyVariable(NaniSaveVariable source) => new()
        {
            Name = source.Name ?? string.Empty,
            ValueKind = source.ValueKind ?? string.Empty,
            StringValue = source.StringValue ?? string.Empty,
            NumberValue = source.NumberValue,
            BooleanValue = source.BooleanValue,
        };

        private static NaniSavePickedChoice CopyPicked(NaniSavePickedChoice source) => new()
        {
            ChoiceId = source.ChoiceId ?? string.Empty,
            ContinueLineIndex = source.ContinueLineIndex,
        };

        private static NaniSaveGosubReturn CopyGosub(NaniSaveGosubReturn source) => new()
        {
            GosubScriptPath = source.GosubScriptPath ?? string.Empty,
            GosubLineIndex = source.GosubLineIndex,
            GosubInlineIndex = source.GosubInlineIndex,
            TargetScriptPath = source.TargetScriptPath ?? string.Empty,
            TargetLabel = source.TargetLabel ?? string.Empty,
            Anchor = new NaniSaveAnchor
            {
                Key = source.Anchor?.Key ?? string.Empty,
                IsSaveMeta = source.Anchor != null && source.Anchor.IsSaveMeta,
            },
        };
    }
}
