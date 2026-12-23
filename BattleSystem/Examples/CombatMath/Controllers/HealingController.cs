using System;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Расчёт итога лечения: доля величины с модификаторами получаемого лечения. Здоровье не меняет и кости не бросает.
    /// </summary>
    internal static class HealingController
    {
        /// <summary>
        /// Делитель итога: доля и множитель модификаторов — в целых процентах (по 10²), перевод величины ×100 в целые
        /// единицы (10²)
        /// </summary>
        private const decimal Divisor = PercentFactor.One * PercentFactor.One * FixedPoint.Scale;

        /// <summary>Итог лечения ×100, вниз до целых единиц; контракт — у операции шины</summary>
        internal static long GetHealing(ExamplePawn recipient, long amount, int sharePercent)
        {
            if (recipient == null)
                throw new ArgumentNullException(nameof(recipient), $"{nameof(GetHealing)}: пешка не задана.");

            CombatMathSettingsController.Get(nameof(GetHealing));
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), amount,
                    $"{nameof(GetHealing)}: пешка {recipient.Id}, величина меньше 0.");
            if (sharePercent < 0)
                throw new ArgumentOutOfRangeException(nameof(sharePercent), sharePercent,
                    $"{nameof(GetHealing)}: пешка {recipient.Id}, доля меньше 0.");

            var factor = PercentFactor.Of(ModifierSumController.SumPercents(recipient, HealingModifierKeys.Received,
                nameof(GetHealing)));
            try
            {
                return (long)(Math.Floor(amount * factor * sharePercent / Divisor) * FixedPoint.Scale);
            }
            catch (OverflowException exception)
            {
                throw new OverflowException(
                    $"{nameof(GetHealing)}: пешка {recipient.Id}, доля {sharePercent} % от величины {amount} с " +
                    $"модификаторами «{HealingModifierKeys.Received}» вышла за предел числа.", exception);
            }
        }
    }
}
