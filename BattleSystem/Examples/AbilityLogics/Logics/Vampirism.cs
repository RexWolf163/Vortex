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
    /// Вампиризм: после каждого удара живой герой лечится на долю здоровья, снятого со всех его целей. Действуют
    /// модификаторы получаемого героем лечения.
    /// </summary>
    /// <remarks>
    /// Здоровья, отнятого добиванием, не видит. Урон в ответ на удар, который черта ставит раньше кадра «после удара»,
    /// герой к этому моменту уже получил: павшего вампиризм не поднимет. Имя поля заморожено: на нём держатся данные
    /// пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class Vampirism : SlotLogic, IAnsweredKindsRequirement, IValueRequirement,
        IAbilityValueSource
    {
        [SerializeField, Min(RecoveryController.MinPercent),
         Tooltip("Доля снятого ударом здоровья, целые проценты; больше 100 — можно.")]
        private int percent = 10;

        /// <summary>«После удара»</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[] { ExampleCallKinds.AfterHit };

        /// <summary>Доля не меньше 1</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Доля снятого здоровья, %", percent,
                RecoveryController.MinPercent);

        /// <summary>Доля снятого здоровья</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,percent);

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание вампиризма с текущей долей</summary>
        public override string Description => $"После удара: герой лечится на {percent} % снятого здоровья.";

        /// <summary>
        /// Вылечить героя один раз за удар — на первой цели кадра, сразу по всем: иначе округление доли случайного вида
        /// съело бы итог по каждой цели отдельно
        /// </summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">
        /// Нет данных шага, или запись о снятом здоровье сделал чужой автор
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения вампиризму не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            if (context.Metadata.CallKind != ExampleCallKinds.AfterHit)
                throw new NotSupportedException(
                    $"{nameof(Vampirism)} не отвечает на вид обращения «{context.Metadata.CallKind}».");

            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var hero = AbilitySlotsController.GetOwner(ability);
            if (!ReferenceEquals(context.Target, context.Metadata.ActualTargets[0]) || hero.IsDead())
                return;

            var hit = context.Root.Metadata;
            var health = hero.GetParameter(ExampleParameterKeys.Hp);
            health.WriteValueTarget(health.ValueInFrame() + RecoveryController.GetVampirism(hero,
                AbilitySlotsController.GetComposition(ability), AbilityJournal.GetPlacementData<StepData>(hit),
                AbilityJournal.ReadOwn<HealthDealt>(hit, ExampleJournalTags.HitDealt, ability), percent), context);
        }
    }
}
