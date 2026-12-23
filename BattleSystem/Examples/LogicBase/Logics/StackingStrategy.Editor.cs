#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    public abstract partial class StackingStrategy
    {
        /// <summary>
        /// Самопроверка семейства: приоритет не меньше 1; параметры конкретной стратегии — в
        /// <see cref="SelfCheckStackingStrategy"/>
        /// </summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckReaction(List<SelfCheckIssue> issues)
        {
            FamilySelfCheck.CheckPriority(issues, this);
            SelfCheckStackingStrategy(issues);
        }

        /// <summary>Самопроверка параметров конкретной стратегии совмещения; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckStackingStrategy(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
