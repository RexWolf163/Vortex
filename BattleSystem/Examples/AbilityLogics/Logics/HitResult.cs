using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция «итог удара»: округляет итог своего удара до целого и пишет, сколько здоровья снято с каждой цели.
    /// Если в способности есть логики «после удара», ставит этот кадр по целям, в которые удар попал.
    /// </summary>
    /// <remarks>
    /// Приоритет — 200: черты, которые меняют урон, отвечают раньше, со строго большим приоритетом. Округлять своё им
    /// нужно, только если они меняют потерю здоровья и вне удара: там итог удара не работает.
    /// В способности с ударом стоит ровно одна.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class HitResult : GameReaction, IFrameRequirement
    {
        /// <summary>
        /// Приоритет итога удара. Реакция на удар с таким же или меньшим приоритетом меняет здоровье уже после записи
        /// итога
        /// </summary>
        internal const int SummaryPriority = 200;

        /// <summary>Удар</summary>
        string IFrameRequirement.RequiredFrameKind => ExampleCallKinds.Hit;

        /// <summary>Ниже приоритета черт, которые меняют урон; при равном порядок не определён</summary>
        int IFrameRequirement.RequiredPriority => SummaryPriority;

        /// <summary>Источник — любой</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание реакции</summary>
        public override string Description => "Округлить урон, записать снятое здоровье, поставить «после удара».";

        /// <summary>Записать итог по каждой цели, в которую удар попал</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя способность</param>
        /// <exception cref="InvalidOperationException">
        /// Основа отклонила запись или кадр, или попадание записал чужой автор
        /// </exception>
        protected override void Respond(in ReactionContext context, TraitInstance own)
        {
            if (!ReferenceEquals(context.Metadata.Executor, own))
                return;

            var landed = AbilityJournal.ReadOwn<ExamplePawn>(context.Metadata, ExampleJournalTags.HitLanded, own);
            foreach (var target in landed)
                AbilityJournal.Write(context.Metadata, ExampleJournalTags.HitDealt, RoundDamage(target, context));

            if (landed.Count == 0 || AbilitySlotsController.GetLogics(own, ExampleCallKinds.AfterHit).Count == 0)
                return;
            if (!ChildFrameController.RequestChildFrame(context, own, ExampleCallKinds.AfterHit, landed, null))
                throw new InvalidOperationException($"{own}: основа отклонила кадр «после удара».");
        }

        /// <summary>
        /// Отбросить дробную часть изменения здоровья и посчитать снятое: меньшее из здоровья до удара и урона. Черты
        /// обратили урон в лечение — снято 0, лечение тоже остаётся целым
        /// </summary>
        private static HealthDealt RoundDamage(ExamplePawn target, in ReactionContext context)
        {
            var health = target.GetParameter(ExampleParameterKeys.Hp).Value;
            var change = health.Accumulator / FixedPoint.Scale * FixedPoint.Scale;
            if (change != health.Accumulator)
                health.SetAccumulator(change, context.Signature);
            return new HealthDealt(target, HitController.GetDealt(health.Value, change), target.IsDead());
        }
    }
}
