#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.CombatMath.Settings
{
    /// <summary>
    /// Редакторная часть элемента «Математика боя»: типы урона для списка выбора и самопроверка — свой список типов,
    /// множитель крита и слоты по тем же правилам, что проверка перед первым расчётом, затем замечания самих правил.
    /// Самопроверку вызывает ассет настроек боя.
    /// </summary>
    internal sealed partial class CombatMathSettings : ISelfCheck
    {
        /// <summary>Типы урона для списка выбора: годные строки в порядке списка, без пустых и повторов</summary>
        internal IEnumerable<string> SelectableDamageTypes
        {
            get
            {
                for (var i = 0; i < damageTypes.Count; i++)
                    if (DamageTypeProblem(i) == null)
                        yield return damageTypes[i];
            }
        }

        /// <summary>Замечания элемента и его правил</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            foreach (var (field, message) in Violations())
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, message));

            issues.AddNested(nameof(damageFormula), damageFormula);
            issues.AddNested(nameof(dodgeChanceFormula), dodgeChanceFormula);
            issues.AddNested(nameof(critChanceFormula), critChanceFormula);
            issues.AddNested(nameof(chanceCheck), chanceCheck);
            return issues;
        }
    }
}
#endif
