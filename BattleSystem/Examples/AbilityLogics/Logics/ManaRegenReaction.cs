using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция «новый ход — вернуть ману»: на волну начала хода владельца ставит дочерний кадр «восстановление маны» и
    /// передаёт в него действия прошлого хода. Сколько маны вернётся, решает <see cref="ManaRegen"/> той же черты.
    /// </summary>
    /// <remarks>
    /// Счётчики и признак «мана не восстанавливается» читает здесь, а не в дочернем кадре. Счётчики обнуляет служебная
    /// реакция с приоритетом 0 в этой же волне, после этой реакции и до дочернего кадра. Бафф с признаком может погаснуть
    /// в этой же волне, но тоже дочерним кадром: восстановление он ещё запрещает.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ManaRegenReaction : GameReaction, IFrameRequirement
    {
        /// <summary>Начало хода</summary>
        string IFrameRequirement.RequiredFrameKind => ExampleCallKinds.TurnStart;

        /// <summary>«Эффекты»: раньше обнуления счётчиков</summary>
        int IFrameRequirement.RequiredPriority => 100;

        /// <summary>Источник — любой: волну начала хода ставит Наблюдатель</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание реакции</summary>
        public override string Description => "Начало хода владельца — восстановить ману по действиям прошлого хода.";

        /// <summary>
        /// Поставить кадр «восстановление маны», если ход начинает владелец и признака «мана не восстанавливается» у него
        /// нет
        /// </summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя черта</param>
        /// <exception cref="InvalidOperationException">
        /// Владелец — не пешка образца; сбор признаков отказал; основа отклонила кадр
        /// </exception>
        protected override void Respond(in ReactionContext context, TraitInstance own)
        {
            var owner = own.Owner as ExamplePawn ?? throw new InvalidOperationException(
                $"Владелец черты {own} — {own.Owner}, а не пешка образца.");
            foreach (var target in context.Metadata.ActualTargets)
            {
                if (!ReferenceEquals(target, owner))
                    continue;
                if (TargetStateController.HasSign(owner, ExampleModifierKeys.ManaRegenBlocked))
                    return;
                var counters = owner.GetExtension<TurnActionCounters>();
                if (!ChildFrameController.RequestChildFrame(context, own, ExampleCallKinds.ManaRegen, new[] { owner },
                        new TurnActions(counters.Attacks, counters.Skills)))
                    throw new InvalidOperationException($"{own}: основа отклонила кадр «восстановление маны».");
                return;
            }
        }
    }
}
