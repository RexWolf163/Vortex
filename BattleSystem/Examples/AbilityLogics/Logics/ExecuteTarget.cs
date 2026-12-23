using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Добивание: после удара живая цель, у которой здоровья осталось строго ниже порога, с заданным шансом гибнет. На
    /// босса не действует.
    /// </summary>
    /// <remarks>
    /// В «снято» и в сводку ударов добивание не входит: вампиризм и мана за убийство его не видят. На запрос предрасчёта
    /// не отвечает: порог сверяется со здоровьем после удара, его знает только проба. Там при шансе меньше 100 —
    /// событие с шансом, при 100 — сразу гибель. Бафф «за удар» (<see cref="ApplyBuff"/>) того же вида цели стоит ниже
    /// добивания: добитая цель баффа не получает; другой порядок состав способности не пропустит. Имена полей
    /// заморожены: на них держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ExecuteTarget : SlotLogic, ITargetKindUser, IAnsweredKindsRequirement,
        IValueRequirement
    {
        /// <summary>«После удара»</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[] { ExampleCallKinds.AfterHit };

        [SerializeReference, InlineProperty, Tooltip("Кого добивает — вид цели удара.")]
        private TargetKind targetKind;

        [SerializeField, Range(TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent),
         Tooltip("Порог здоровья цели, целые проценты максимума; действует строго ниже.")]
        private int thresholdPercent = 10;

        [SerializeField,
         Range(LogicRequirementController.MinChancePercent, LogicRequirementController.MaxChancePercent),
         Tooltip("Шанс добить, целые проценты; 100 — всегда, без броска.")]
        private int chancePercent = 100;

        /// <summary>Порог и шанс от 1 до 100</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems)
        {
            LogicRequirementController.CheckRange(problems, nameof(thresholdPercent), "Порог здоровья, %",
                thresholdPercent, TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent);
            LogicRequirementController.CheckChance(problems, nameof(chancePercent), "Шанс добить, %", chancePercent);
        }

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание добивания с текущими числами</summary>
        public override string Description =>
            $"После удара: здоровье цели ниже {thresholdPercent} % — с шансом {chancePercent} % гибнет; не босс.";

        /// <summary>Вид цели добивания</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>После удара — добить цель кадра</summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Нет данных шага, или основа отклонила запись</exception>
        /// <exception cref="NotSupportedException">Вид обращения добиванию не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            if (context.Metadata.CallKind != ExampleCallKinds.AfterHit)
                throw new NotSupportedException(
                    $"{nameof(ExecuteTarget)} не отвечает на вид обращения «{context.Metadata.CallKind}».");

            var target = (ExamplePawn)context.Target;
            var targets = AbilityJournal.GetPlacementData<StepData>(context.Root.Metadata).Targets;
            if (HitController.IsStruck(this, targets, target) && CanExecute(target) && CombatMathBus.RollChance(context.Metadata, target,
                    ImpactNumberKeys.ExecuteChance, chancePercent))
                target.GetParameter(ExampleParameterKeys.Hp).WriteValueTarget(0, context);
        }

        /// <summary>Живую цель можно добить: здоровье ниже порога, не босс</summary>
        private bool CanExecute(ExamplePawn target) =>
            TargetStateController.IsHealthBelow(target, thresholdPercent) &&
            !TargetStateController.HasSign(target, ExampleModifierKeys.Boss);
    }
}
