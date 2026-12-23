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
    /// <summary>Цена маной: постоянная сумма, потратить можно всю ману</summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class ManaPrice : AbilityPrice
    {
        [SerializeField, Min(1), Tooltip("Сколько маны стоит применение, целые единицы; не меньше 1.")]
        private int mana = 1;

        /// <summary>Описание цены с текущей суммой</summary>
        public override string Description => $"Цена: {mana} маны.";

        /// <summary>Ресурс — мана</summary>
        public override string Resource => ExampleParameterKeys.Mana;

        /// <summary>Сумма маны и вся мана владельца; мана ниже 0 — доступно 0</summary>
        internal override PricePart GetPart(TraitInstance ability, ExamplePawn owner) =>
            new(Resource, mana, Math.Max(0, owner.GetParameter(Resource).ValueInFrame()) / FixedPoint.Scale);

        /// <summary>Списать ману</summary>
        /// <exception cref="InvalidOperationException">Маны в кадре оплаты меньше, чем в ответе волны</exception>
        internal override void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context)
        {
            var parameter = context.Target.GetParameter(Resource);
            var rest = parameter.ValueInFrame() - line.Total * FixedPoint.Scale;
            if (rest < 0)
                throw new InvalidOperationException(
                    $"Оплата {ability}: нужно {line.Total} маны, а в кадре оплаты её уже меньше.");
            parameter.WriteValueTarget(rest, context);
        }

        /// <summary>Сумма не меньше 1</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            CheckAmount(problems, nameof(mana), "Цена, мана", mana);
    }
}
