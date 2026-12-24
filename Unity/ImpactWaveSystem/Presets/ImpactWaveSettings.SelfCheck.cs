#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Unity.ImpactWaveSystem.Presets
{
    /// <summary>
    /// Редакторная часть ассета настроек: самопроверка для тестов данных и её показ в инспекторе из одного источника —
    /// у включённого лимита значение больше 0, бюджет уступки больше 0.
    /// </summary>
    /// <remarks>
    /// Лимит проверяется по тому же снимку, что получает ядро. Самопроверка только читает; кэша нет — проверка дешёвая.
    /// </remarks>
    internal sealed partial class ImpactWaveSettings : ISelfCheck
    {
        /// <summary>
        /// Самопроверка настроек: каждое нарушение значений — ошибка с путём поля; второй такой ассет в папках
        /// <c>Resources</c> — ошибка без поля.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = CheckValues();
            issues.AddResourcesDuplicates(this);
            return issues;
        }

        // Значения настроек — дешёвая часть, общая для самопроверки и инспектора
        private List<SelfCheckIssue> CheckValues()
        {
            var issues = new List<SelfCheckIssue>();
            CheckLimit(issues, nameof(depth), "глубина", depth.ToLimit());
            CheckLimit(issues, nameof(width), "ширина", width.ToLimit());
            CheckLimit(issues, nameof(framesPerRoot), "кадров на корень", framesPerRoot.ToLimit());
            if (budgetMs <= 0)
                issues.Add(new SelfCheckIssue(nameof(budgetMs), SelfCheckIssueKind.Error,
                    $"Бюджет уступки {budgetMs} мс: значение должно быть больше 0."));
            return issues;
        }

        /// <summary>Находки самопроверки под полями ассета.</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            var issues = CheckValues();
            for (var i = 0; i < issues.Count; i++)
                EditorGUILayout.HelpBox($"{issues[i].Field}: {issues[i].Message}", MessageType.Error);
        }

        /// <summary>Включённый лимит со значением не больше 0 — ошибка на значении лимита.</summary>
        private static void CheckLimit(List<SelfCheckIssue> issues, string path, string name, ImpactLimit limit)
        {
            if (!limit.IsEnabled || limit.Value > 0)
                return;

            issues.Add(new SelfCheckIssue(path + ".value", SelfCheckIssueKind.Error,
                $"Лимит «{name}» включён со значением {limit.Value}: у включённого лимита значение должно быть больше 0 — " +
                "задайте значение или выключите контроль."));
        }
    }
}
#endif
