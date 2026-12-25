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
    /// Добивание: после удара живая цель, у которой здоровья осталось строго ниже порога, гибнет. На босса не действует.
    /// Порог и шанс задают <see cref="HealthThreshold"/> и <see cref="Chance"/> в слотах прямо над ней; шанса нет —
    /// добивает всегда.
    /// </summary>
    /// <remarks>
    /// В «снято» и в сводку ударов добивание не входит: вампиризм и мана за убийство его не видят. На запрос предрасчёта
    /// не отвечает: порог сверяется со здоровьем после удара, его знает только проба. Там при шансе меньше 100 —
    /// событие с шансом, при 100 — сразу гибель. Бафф «за удар» (<see cref="ApplyBuff"/>) того же вида цели стоит ниже
    /// добивания: добитая цель баффа не получает; другой порядок состав способности не пропустит. Имя поля заморожено: на
    /// нём держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ExecuteTarget : SlotLogic, ITargetKindUser, IAnsweredKindsRequirement, IConditionUser
    {
        /// <summary>«После удара»</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[] { ExampleCallKinds.AfterHit };

        [SerializeReference, InlineProperty, Tooltip("Кого добивает — вид цели удара.")]
        private TargetKind targetKind;

        /// <summary>Порог здоровья цели и шанс</summary>
        ConditionKinds IConditionUser.AllowedConditions => ConditionKinds.HealthThreshold | ConditionKinds.Chance;

        /// <summary>Порог здоровья цели: без него гибла бы любая задетая цель</summary>
        ConditionKinds IConditionUser.RequiredConditions => ConditionKinds.HealthThreshold;

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание добивания</summary>
        public override string Description => "После удара: цель со здоровьем ниже порога гибнет; не босс.";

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
            if (!HitController.IsStruck(this, targets, target))
                return;

            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var conditions = AbilitySlotsController.GetConditions(ability, this);
            if (TargetStateController.IsHealthAllowed(target, conditions) &&
                !TargetStateController.HasSign(target, ExampleModifierKeys.Boss) &&
                CombatMathBus.RollChance(context.Metadata, target, ImpactNumberKeys.ExecuteChance,
                    conditions.ChancePercent))
                target.GetParameter(ExampleParameterKeys.Hp).WriteValueTarget(0, context);
        }
    }
}
