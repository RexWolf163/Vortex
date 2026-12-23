#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Редакторная часть вклада в удар: самопроверка метки и видов обращения, затем параметров наследника. Данные не
    /// меняет.
    /// </summary>
    public abstract partial class HitContributionLogic
    {
        /// <summary>
        /// Метка, которую складывает удар; видов обращения нет — вклад спрашивает удар; затем
        /// <see cref="SelfCheckContribution"/>
        /// </summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            if (!IsContributionTag(Tag))
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"Вклад {GetType().Name}: метку «{Tag}» удар не складывает."));
            SelfCheckContribution(issues);
        }

        /// <summary>Самопроверка параметров наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckContribution(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
