#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть добивания: самопроверка видов, порога и шанса. Данные не меняет.</summary>
    public sealed partial class ExecuteTarget
    {
        /// <summary>Вид обращения — «после удара», вид цели задан, порог и шанс от 1 до 100</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
            KindSelfCheck.CheckValues(issues, this);
        }
    }
}
#endif
