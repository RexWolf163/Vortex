using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Мана за убийство: если от ударов применения кто-то погиб, живой герой один раз получает долю своего максимума
    /// маны. Число погибших не важно.
    /// </summary>
    /// <remarks>
    /// Смотрит сводку ударов, поэтому погибших от добивания и от черт не видит. Героя, павшего к шагу «поддержка»,
    /// пропускает; поднятого воскрешением из слота выше — нет, он уже живой. В способности — не больше одной такой логики. Имя поля заморожено: на
    /// нём держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ManaOnKill : SlotLogic, IAnsweredKindsRequirement, IValueRequirement,
        IAbilityValueSource
    {
        [SerializeField, Range(RecoveryController.MinPercent, RecoveryController.MaxPercent),
         Tooltip("Доля максимума маны героя, целые проценты.")]
        private int percent = 10;

        /// <summary>«Поддержка»</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[] { ExampleCallKinds.AbilitySupport };

        /// <summary>Доля от 1 до 100</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Доля максимума маны, %", percent,
                RecoveryController.MinPercent, RecoveryController.MaxPercent);

        /// <summary>Доля максимума маны</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,percent);

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание с текущей долей</summary>
        public override string Description => $"Удар убил цель: герою — {percent} % максимума маны, раз за применение.";

        /// <summary>Вернуть ману герою; остальные цели кадра пропускает</summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Нет данных шага, или цель сводки не принадлежит ударам</exception>
        /// <exception cref="NotSupportedException">Вид обращения логике не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            if (context.Metadata.CallKind != ExampleCallKinds.AbilitySupport)
                throw new NotSupportedException(
                    $"{nameof(ManaOnKill)} не отвечает на вид обращения «{context.Metadata.CallKind}».");

            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var hero = AbilitySlotsController.GetOwner(ability);
            if (!ReferenceEquals(context.Target, hero) || hero.IsDead())
                return;

            var mana = hero.GetParameter(ExampleParameterKeys.Mana);
            mana.WriteValueTarget(mana.ValueInFrame() + RecoveryController.GetManaOnKill(hero,
                AbilitySlotsController.GetComposition(ability),
                AbilityJournal.GetPlacementData<StepData>(context.Metadata), percent), context);
        }
    }
}
