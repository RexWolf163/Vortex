#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    public abstract partial class GameReaction
    {
        /// <summary>
        /// Самопроверка семейства: приоритет не меньше 1; параметры конкретной реакции — в
        /// <see cref="SelfCheckGameReaction"/>
        /// </summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckReaction(List<SelfCheckIssue> issues)
        {
            FamilySelfCheck.CheckPriority(issues, this);
            SelfCheckGameReaction(issues);
        }

        /// <summary>Самопроверка параметров конкретной игровой реакции; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckGameReaction(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
