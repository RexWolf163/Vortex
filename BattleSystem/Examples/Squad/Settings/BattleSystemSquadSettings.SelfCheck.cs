#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Squad.Settings
{
    /// <summary>
    /// Самопроверка настроек отряда для Data Tests: один ассет в папках <c>Resources</c>, слот формулы заполнен, её
    /// параметры годны. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemSquadSettings : ISelfCheck
    {
        /// <summary>Самопроверка настроек отряда</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            if (experienceFormula == null)
                issues.Add(new SelfCheckIssue(nameof(experienceFormula), SelfCheckIssueKind.Error,
                    "Формула опыта не задана: опыт начислить нельзя."));
            else
                issues.AddNested(nameof(experienceFormula), experienceFormula);
            return issues;
        }
    }
}
#endif
