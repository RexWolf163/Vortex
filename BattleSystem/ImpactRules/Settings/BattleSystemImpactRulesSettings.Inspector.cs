#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Редакторная часть ассета настроек основы: показ замечаний самопроверки под полями (кэш до изменения данных),
    /// добавление ряда шкалы и вида обращения изменяемыми.
    /// </summary>
    public sealed partial class BattleSystemImpactRulesSettings
    {
        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>Замечания самопроверки под полями ассета; самопроверка — один раз до изменения данных</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= SelfCheck();
            for (var i = 0; i < _shownIssues.Count; i++)
                EditorGUILayout.HelpBox($"{_shownIssues[i].Field}: {_shownIssues[i].Message}", MessageType.Error);
        }

        /// <summary>Данные ассета изменены (инспектор, отмена, загрузка) — сбросить кэш показа самопроверки</summary>
        private void OnValidate() => _shownIssues = null;

        /// <summary>Новый ряд шкалы из инспектора — изменяемый, с пустым ключом</summary>
        private PriorityBand NewBand() => new(string.Empty, 0);

        /// <summary>Новый вид обращения из инспектора — изменяемый, с пустым ключом</summary>
        private CallKindEntry NewCallKind() => new(string.Empty);

        /// <summary>Новый тег журнала из инспектора — изменяемый, с пустым ключом</summary>
        private JournalTagEntry NewJournalTag() => new(string.Empty);
    }
}
#endif
