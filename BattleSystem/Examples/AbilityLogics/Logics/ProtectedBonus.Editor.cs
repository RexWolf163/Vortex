#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть вклада «по защищённому»: самопроверка вида цели. Данные не меняет.</summary>
    public sealed partial class ProtectedBonus
    {
        /// <summary>Вид цели задан</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckContribution(List<SelfCheckIssue> issues) =>
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
    }
}
#endif
