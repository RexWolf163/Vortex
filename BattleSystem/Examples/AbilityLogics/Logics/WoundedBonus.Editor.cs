#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть вклада «по раненому»: самопроверка вида цели и порога. Данные не меняет.</summary>
    public sealed partial class WoundedBonus
    {
        /// <summary>Вид цели задан, порог от 1 до 100</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckContribution(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
            KindSelfCheck.CheckValues(issues, this);
        }
    }
}
#endif
