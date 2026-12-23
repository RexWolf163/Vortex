#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    /// <summary>
    /// Самопроверка, общая для семейств реакций: приоритет реакции семейства не меньше 1 — она идёт раньше валидатора
    /// итога кадра (приоритет 0) у любой пешки. Единственное место правила для обоих семейств.
    /// </summary>
    internal static class FamilySelfCheck
    {
        /// <summary>Наименьший приоритет реакции семейства</summary>
        internal const int MinPriority = 1;

        /// <summary>Приоритет реакции семейства не меньше <see cref="MinPriority"/>; иначе — ошибка</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="logic">Реакция семейства</param>
        internal static void CheckPriority(List<SelfCheckIssue> issues, SlotLogic logic)
        {
            if (logic.Priority < MinPriority)
                issues.Add(new SelfCheckIssue(SlotLogic.PriorityField, SelfCheckIssueKind.Error,
                    $"Приоритет {logic.Priority} меньше {MinPriority}: реакция семейства должна идти раньше " +
                    "валидатора итога кадра (приоритет 0)."));
        }
    }
}
#endif
