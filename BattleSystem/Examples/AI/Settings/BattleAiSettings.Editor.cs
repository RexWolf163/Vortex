#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Settings
{
    /// <summary>
    /// Самопроверка настроек ИИ: стороны, пауза, общий список и место для выбранного ИИ у пешки. Вызывает ассет настроек
    /// боя.
    /// </summary>
    public sealed partial class BattleAiSettings : ISelfCheck
    {
        /// <summary>Замечания настроек ИИ</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            for (var i = 0; i < sides.Count; i++)
                if (sides[i] != 0 && sides[i] != 1)
                    issues.Add(Error($"{nameof(sides)}[{i}]", $"Стороны {sides[i]} в бою нет: только 0 и 1."));
                else if (sides.IndexOf(sides[i]) < i)
                    issues.Add(Error($"{nameof(sides)}[{i}]", $"Сторона {sides[i]} повторяется."));

            if (!(pauseSeconds >= 0f) || !float.IsFinite(pauseSeconds))
                issues.Add(Error(nameof(pauseSeconds), $"Пауза {pauseSeconds} с — нужно конечное число не меньше 0."));

            issues.AddNested(nameof(commonList), commonList);

            var battle = SettingsAssetFinder.Find<BattleSystemBattleSettings>(out _);
            if (battle != null && !battle.PawnExtensions.Any(extension => extension is SelectedAi))
                issues.Add(Error(string.Empty, $"В расширениях пешки настроек боя нет {nameof(SelectedAi)}: на первом " +
                                               "ходу моба бой уйдёт в «Отказ». Прежние сохранения с боем после " +
                                               "добавления не загрузятся."));
            return issues;
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
