#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Самопроверка настройки, общая для логик пакета: адресует полям расхождения, которые нашёл
    /// <see cref="LogicRequirementController"/>.
    /// </summary>
    internal static class KindSelfCheck
    {
        /// <summary>Виды обращения логики — ровно объявленные</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="logic">Логика</param>
        internal static void CheckAnswered(List<SelfCheckIssue> issues, SlotLogic logic)
        {
            // Незаданный список называет самопроверка основы
            if (logic.AnsweredKinds != null)
                Add(issues, SlotLogic.AnsweredKindsField, LogicRequirementController.CheckAnsweredKinds(logic));
        }

        /// <summary>Вид кадра и приоритет реакции — объявленные</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="reaction">Реакция</param>
        internal static void CheckReaction(List<SelfCheckIssue> issues, TraitReaction reaction)
        {
            if (reaction.FrameKinds != null)
                Add(issues, TraitReaction.FrameKindsField, LogicRequirementController.CheckFrameKinds(reaction));
            var priority = LogicRequirementController.CheckPriority(reaction);
            if (priority != null)
                issues.Add(new SelfCheckIssue(SlotLogic.PriorityField, SelfCheckIssueKind.Error, priority));
        }

        /// <summary>Вид цели задан; затем его собственная самопроверка</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Имя поля</param>
        /// <param name="user">Логика с видом цели</param>
        internal static void CheckTargetKind(List<SelfCheckIssue> issues, string field, ITargetKindUser user)
        {
            var problem = LogicRequirementController.CheckTargetKind(user);
            if (problem != null)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, problem));
            else
                issues.AddNested(field, user.TargetKind);
        }

        /// <summary>Значения настройки годны</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="requirement">Логика или вид цели; null — требований к значениям нет</param>
        internal static void CheckValues(List<SelfCheckIssue> issues, IValueRequirement requirement)
        {
            foreach (var problem in LogicRequirementController.CheckValues(requirement))
                issues.Add(new SelfCheckIssue(problem.Field, SelfCheckIssueKind.Error, problem.Text));
        }

        private static void Add(List<SelfCheckIssue> issues, string field, List<string> problems)
        {
            foreach (var problem in problems)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, problem));
        }
    }
}
#endif
