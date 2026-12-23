using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция «перезарядка»: на волну начала хода владельца ставит дочерний кадр «перезарядка». Сколько зарядов
    /// вернётся, решает <see cref="ChargePrice"/> той же способности.
    /// </summary>
    /// <remarks>Сама реакция поле не пишет: начать его изменение реакция не может.</remarks>
    [Serializable, Preserve]
    public sealed partial class ChargeRecovery : GameReaction, IFrameRequirement
    {
        /// <summary>Начало хода</summary>
        string IFrameRequirement.RequiredFrameKind => ExampleCallKinds.TurnStart;

        /// <summary>«Эффекты»: поставить кадр после тех, кто меняет саму волну</summary>
        int IFrameRequirement.RequiredPriority => 100;

        /// <summary>Источник — любой: волну начала хода ставит Наблюдатель</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание реакции</summary>
        public override string Description => "Начало хода владельца — вернуть заряды способности.";

        /// <summary>Поставить кадр «перезарядка», если ход начинает владелец</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя способность</param>
        /// <exception cref="InvalidOperationException">Основа отклонила дочерний кадр</exception>
        protected override void Respond(in ReactionContext context, TraitInstance own)
        {
            var owner = AbilitySlotsController.GetOwner(own);
            foreach (var target in context.Metadata.ActualTargets)
            {
                if (!ReferenceEquals(target, owner))
                    continue;
                if (!ChildFrameController.RequestChildFrame(context, own, ExampleCallKinds.AbilityRecharge,
                        new[] { owner }, null))
                    throw new InvalidOperationException($"{own}: основа отклонила кадр «перезарядка».");
                return;
            }
        }
    }
}
