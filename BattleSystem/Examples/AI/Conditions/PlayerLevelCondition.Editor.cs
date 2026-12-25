#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Conditions
{
    /// <summary>Самопроверка условия по уровню: границы и вид уровня.</summary>
    public sealed partial class PlayerLevelCondition
    {
        /// <summary>«От» не меньше 1 и не больше «до», вид уровня существует</summary>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (!Enum.IsDefined(typeof(LevelMeasure), measure))
                issues.Add(Error(nameof(measure), $"Вида уровня {(int)measure} не существует."));
            if (from < 1)
                issues.Add(Error(nameof(from), $"Уровень «от» — {from}, а нужно не меньше 1."));
            if (to < from)
                issues.Add(Error(nameof(to), $"Уровень «до» — {to}, меньше «от» ({from}): условие не выполнится никогда."));
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
