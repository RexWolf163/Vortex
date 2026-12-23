using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Цена долей текущего здоровья, вниз до целого. Потратить можно всё, кроме единицы: оплата не убивает владельца.
    /// </summary>
    /// <remarks>
    /// Когда доля меньше единицы здоровья, цена — 0: 1 % от 99 единиц не стоит ничего. Имя поля заморожено: на нём
    /// держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class HealthSharePrice : AbilityPrice
    {
        private const int MinPercent = 1;
        private const int MaxPercent = 99;

        [SerializeField, Range(MinPercent, MaxPercent), Tooltip("Доля текущего здоровья, целые проценты; от 1 до 99.")]
        private int percent = MinPercent;

        /// <summary>Описание цены с текущей долей</summary>
        public override string Description => $"Цена: {percent} % текущего здоровья, вниз до целого; остаётся не меньше 1.";

        /// <summary>Ресурс — здоровье</summary>
        public override string Resource => ExampleParameterKeys.Hp;

        /// <summary>Доля текущего здоровья и здоровье без единицы</summary>
        internal override PricePart GetPart(TraitInstance ability, ExamplePawn owner)
        {
            var health = Math.Max(0, owner.GetParameter(Resource).ValueInFrame());
            return new PricePart(Resource, health * percent / (100 * FixedPoint.Scale),
                Math.Max(0, health - FixedPoint.Scale) / FixedPoint.Scale);
        }

        /// <summary>Списать здоровье</summary>
        /// <exception cref="InvalidOperationException">После оплаты осталось бы меньше единицы здоровья</exception>
        internal override void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context)
        {
            var parameter = context.Target.GetParameter(Resource);
            var rest = parameter.ValueInFrame() - line.Total * FixedPoint.Scale;
            if (rest < FixedPoint.Scale)
                throw new InvalidOperationException(
                    $"Оплата {ability}: цена {line.Total} здоровья не оставляет владельцу и единицы.");
            parameter.WriteValueTarget(rest, context);
        }

        /// <summary>Доля от 1 до 99</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            CheckAmount(problems, nameof(percent), "Цена, доля здоровья, %", percent, MaxPercent);
    }
}
