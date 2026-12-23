#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>Редакторная часть цены: самопроверка видов обращения и значений наследника. Данные не меняет.</summary>
    public abstract partial class AbilityPrice
    {
        /// <summary>Виды обращения — ровно те, на которые цена отвечает; значения годны</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckValues(issues, this);
        }
    }
}
#endif
