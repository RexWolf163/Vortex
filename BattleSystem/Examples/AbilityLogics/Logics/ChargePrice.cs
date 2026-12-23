using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Цена зарядом: применение тратит один заряд, перезарядка возвращает их число на ход. Остаток — поле черты
    /// <see cref="AbilityFieldKeys.Charge"/>, кроме этой логики его никто не пишет.
    /// </summary>
    /// <remarks>
    /// Кадр «перезарядка» ставит <see cref="ChargeRecovery"/> — без неё заряды не вернутся. Имя поля заморожено: на нём
    /// держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class ChargePrice : AbilityPrice, IFieldKeyUser
    {
        [SerializeField, Min(1), Tooltip("Сколько раз за ход можно применить способность; не меньше 1.")]
        private int chargesPerTurn = 1;

        /// <summary>Описание цены с текущим числом зарядов</summary>
        public override string Description => $"Цена: 1 заряд; зарядов на ход — {chargesPerTurn}.";

        /// <summary>Ресурс — заряд способности</summary>
        public override string Resource => AbilityFieldKeys.Charge;

        /// <summary>Поле черты с остатком зарядов</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => new[] { AbilityFieldKeys.Charge };

        private protected override IReadOnlyList<string> RequiredKinds => new[]
        {
            ExampleCallKinds.AbilityForecast, ExampleCallKinds.AbilityPayment, ExampleCallKinds.AbilityRecharge
        };

        /// <summary>Один заряд и остаток зарядов</summary>
        internal override PricePart GetPart(TraitInstance ability, ExamplePawn owner) =>
            new(Resource, 1, Math.Max(0, ability.GetValue(AbilityFieldKeys.Charge)) / FixedPoint.Scale);

        /// <summary>Списать заряды</summary>
        /// <exception cref="InvalidOperationException">Зарядов не хватает, или основа отклонила запись</exception>
        internal override void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context)
        {
            var spent = line.Total * FixedPoint.Scale;
            if (ability.GetValue(AbilityFieldKeys.Charge) < spent)
                throw new InvalidOperationException(
                    $"Оплата {ability}: нужно зарядов {line.Total}, а в кадре оплаты их уже меньше.");
            AddCharges(ability, -spent, context);
        }

        /// <summary>Перезарядка: вернуть заряды до числа на ход</summary>
        /// <exception cref="InvalidOperationException">Основа отклонила запись</exception>
        private protected override void ExecuteOther(TraitInstance ability, in CapsuleContext context)
        {
            if (!string.Equals(context.Metadata.CallKind, ExampleCallKinds.AbilityRecharge, StringComparison.Ordinal))
            {
                base.ExecuteOther(ability, context);
                return;
            }

            AddCharges(ability, chargesPerTurn * FixedPoint.Scale - ability.GetValue(AbilityFieldKeys.Charge), context);
        }

        private static void AddCharges(TraitInstance ability, long delta, in CapsuleContext context)
        {
            if (!ability.AddToField(AbilityFieldKeys.Charge, delta, context))
                throw new InvalidOperationException($"{ability}: основа отклонила запись зарядов.");
        }

        /// <summary>Зарядов на ход не меньше 1: иначе способность не применить никогда</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(chargesPerTurn), "Зарядов на ход", chargesPerTurn, 1);
    }
}
