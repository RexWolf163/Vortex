using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Логика удара и вклады той же способности, которые к ней относятся.</summary>
    internal sealed class HitComposition
    {
        /// <summary>Удар с вкладами</summary>
        /// <param name="hit">Логика удара</param>
        /// <param name="contributions">Вклады с их условиями в порядке слотов; не меняются</param>
        internal HitComposition(AbilityHit hit,
            IReadOnlyList<(HitContributionLogic Logic, LogicConditions Conditions)> contributions)
        {
            Hit = hit;
            Contributions = contributions;
        }

        /// <summary>Логика удара</summary>
        internal AbilityHit Hit { get; }

        /// <summary>Вклады удара с их условиями в порядке слотов; где они стоят относительно удара, не важно</summary>
        internal IReadOnlyList<(HitContributionLogic Logic, LogicConditions Conditions)> Contributions { get; }
    }
}
