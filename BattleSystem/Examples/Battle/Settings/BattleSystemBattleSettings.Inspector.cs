#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Редакторная часть ассета настроек боя: показ замечаний самопроверки под полями (кэш до изменения данных).
    /// </summary>
    public sealed partial class BattleSystemBattleSettings
    {
        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>Замечания самопроверки под полями ассета; самопроверка — один раз до изменения данных</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= SelfCheck();
            foreach (var issue in _shownIssues)
                EditorGUILayout.HelpBox($"{issue.Field}: {issue.Message}", ToMessageType(issue.Kind));
        }

        /// <summary>Данные ассета изменены (инспектор, отмена, загрузка) — сбросить кэш показа самопроверки</summary>
        private void OnValidate() => _shownIssues = null;

        /// <summary>Что делает выбранный режим случайности — подсказка над полем</summary>
        private string RandomModeInfo => randomMode switch
        {
            BattleRandomMode.Normal =>
                "Новое зерно и на старте, и при загрузке: после загрузки броски выпадут иначе.",
            BattleRandomMode.Reproducible =>
                "Новое зерно на старте; после загрузки броски продолжаются с места сохранения.",
            BattleRandomMode.Debug =>
                "Каждый новый бой — с отладочного зерна; после загрузки броски продолжаются с места сохранения.",
            _ => throw new ArgumentOutOfRangeException(nameof(randomMode), randomMode, "Неизвестный режим.")
        };

        private static MessageType ToMessageType(SelfCheckIssueKind kind) => kind switch
        {
            SelfCheckIssueKind.Error => MessageType.Error,
            SelfCheckIssueKind.Warning => MessageType.Warning,
            _ => MessageType.Info
        };
    }
}
#endif
