using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Цена здоровьем. Потратить можно всё, кроме единицы: оплата не убивает владельца. Наследник говорит, сколько.
    /// </summary>
    [Serializable]
    public abstract class HealthCost : AbilityPrice
    {
        /// <summary>Только для цен пакета</summary>
        private protected HealthCost()
        {
        }

        /// <summary>Ресурс — здоровье</summary>
        public sealed override string Resource => ExampleParameterKeys.Hp;

        /// <summary>Цена до влияний, целые единицы, не ×100</summary>
        /// <param name="health">Текущее здоровье владельца, ×100; не меньше 0</param>
        private protected abstract long GetSum(long health);

        /// <summary>Сумма наследника и здоровье без единицы</summary>
        internal sealed override PricePart GetPart(TraitInstance ability, ExamplePawn owner)
        {
            var health = Math.Max(0, owner.GetParameter(Resource).ValueInFrame());
            return new PricePart(Resource, GetSum(health),
                Math.Max(0, health - FixedPoint.Scale) / FixedPoint.Scale);
        }

        /// <summary>Списать здоровье</summary>
        /// <exception cref="InvalidOperationException">После оплаты осталось бы меньше единицы здоровья</exception>
        internal sealed override void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context)
        {
            var parameter = context.Target.GetParameter(Resource);
            var rest = parameter.ValueInFrame() - line.Total * FixedPoint.Scale;
            if (rest < FixedPoint.Scale)
                throw new InvalidOperationException(
                    $"Оплата {ability}: цена {line.Total} здоровья не оставляет владельцу и единицы.");
            parameter.WriteValueTarget(rest, context);
        }
    }
}
