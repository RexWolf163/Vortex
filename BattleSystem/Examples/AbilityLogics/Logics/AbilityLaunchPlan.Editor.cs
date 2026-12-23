#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть плана применения: самопроверка числа ударов. Данные не меняет.</summary>
    public sealed partial class AbilityLaunchPlan
    {
        /// <summary>Число ударов в диапазоне — то же правило, что у плана</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (!IsValidHits(hits))
                issues.Add(new SelfCheckIssue(nameof(hits), SelfCheckIssueKind.Error,
                    $"Число ударов {hits} должно быть от {MinHits} до {MaxHits} — запуск прервётся исключением."));
        }
    }
}
#endif
