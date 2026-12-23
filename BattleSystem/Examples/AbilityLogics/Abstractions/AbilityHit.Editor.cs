#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Редакторная часть удара: самопроверка видов обращения и вида цели, затем параметров наследника. Данные не меняет.
    /// </summary>
    public abstract partial class AbilityHit
    {
        /// <summary>
        /// Виды обращения — предрасчёт и удар, вид цели задан, значения годны; затем <see cref="SelfCheckHit"/>
        /// </summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
            KindSelfCheck.CheckValues(issues, this as IValueRequirement);
            SelfCheckHit(issues);
        }

        /// <summary>Самопроверка параметров наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckHit(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
