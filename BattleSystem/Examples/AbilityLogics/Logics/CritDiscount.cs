using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Model;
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
    /// Скидка за криты: каждый крит применения удешевляет следующее применение этой же способности. Скидка копится в
    /// завершении, а оплата тратит её всю, даже если она больше цены.
    /// </summary>
    /// <remarks>
    /// Накопленное — поле черты <see cref="AbilityFieldKeys.Discount"/>, кроме этой логики его никто не пишет.
    /// Прерванное применение до завершения не доходит и скидки не даёт. Имя поля заморожено: на нём держатся данные
    /// пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class CritDiscount : SlotLogic, IFieldKeyUser, IAnsweredKindsRequirement,
        IValueRequirement, IAbilityValueSource
    {
        [SerializeField, Min(1), Tooltip("На сколько маны один крит удешевит следующее применение; не меньше 1.")]
        private int manaPerCrit = 1;

        /// <summary>Предрасчёт, оплата, завершение</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[]
        {
            ExampleCallKinds.AbilityForecast, ExampleCallKinds.AbilityPayment, ExampleCallKinds.AbilityFinish
        };

        /// <summary>Скидка за крит не меньше 1</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(manaPerCrit), "Мана за крит", manaPerCrit, 1);

        /// <summary>Скидка за один крит</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,manaPerCrit);

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца: владелец способности</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание скидки с текущей величиной</summary>
        public override string Description => $"Каждый крит: следующее применение дешевле на {manaPerCrit} маны.";

        /// <summary>Поле черты с накопленной скидкой</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => new[] { AbilityFieldKeys.Discount };

        /// <summary>Предрасчёт — назвать скидку, оплата — обнулить, завершение — накопить</summary>
        /// <param name="context">Вход капсулы; цель — владелец способности</param>
        /// <exception cref="InvalidOperationException">Нет данных шага, или основа отклонила запись</exception>
        /// <exception cref="NotSupportedException">Вид обращения скидке не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var saved = ability.GetValue(AbilityFieldKeys.Discount);
            switch (context.Metadata.CallKind)
            {
                case ExampleCallKinds.AbilityForecast:
                    if (saved > 0)
                        AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityPriceShift, new PriceInfluence(
                            ExampleParameterKeys.Mana, 0, checked((int)(-saved / FixedPoint.Scale))));
                    break;
                case ExampleCallKinds.AbilityPayment:
                    AddDiscount(ability, -saved, context);
                    break;
                case ExampleCallKinds.AbilityFinish:
                    AddDiscount(ability, CountCrits(context.Metadata) * manaPerCrit * FixedPoint.Scale, context);
                    break;
                default:
                    throw new NotSupportedException(
                        $"{nameof(CritDiscount)} не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }

        private static long CountCrits(CallMetadata metadata)
        {
            long crits = 0;
            foreach (var row in AbilityJournal.GetPlacementData<StepData>(metadata).Summary)
                if (row.IsCritical)
                    crits++;
            return crits;
        }

        private static void AddDiscount(TraitInstance ability, long delta, in CapsuleContext context)
        {
            if (!ability.AddToField(AbilityFieldKeys.Discount, delta, context))
                throw new InvalidOperationException($"{ability}: основа отклонила запись скидки.");
        }
    }
}
