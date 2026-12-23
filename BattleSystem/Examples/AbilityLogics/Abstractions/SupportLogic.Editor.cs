#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Редакторная часть логики поддержки: самопроверка видов обращения, вида цели и значений наследника. Данные не
    /// меняет.
    /// </summary>
    public abstract partial class SupportLogic
    {
        /// <summary>Виды обращения — ровно объявленные, вид цели задан, значения годны</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
            KindSelfCheck.CheckValues(issues, this);
            if (targetKind != null && GetTargetKindWarning() is { } warning)
                issues.Add(new SelfCheckIssue(nameof(targetKind), SelfCheckIssueKind.Warning, warning));
        }

        /// <summary>
        /// Чем подозрителен годный вид цели: сочетание законно, но чаще это ошибка. Бой такую способность применит
        /// </summary>
        /// <returns>Текст предупреждения; null — ничем</returns>
        private protected virtual string GetTargetKindWarning() => null;
    }
}
#endif
