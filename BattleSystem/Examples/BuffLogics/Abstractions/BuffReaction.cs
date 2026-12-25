using System;
using System.Linq;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    /// <summary>
    /// Основа реакций баффа на то, что происходит с его носителем. До наследника доходит только кадр, в котором носитель
    /// — фактическая цель и жив, а сам бафф не погашен.
    /// </summary>
    /// <remarks>
    /// Отбор закрыт: наследник называет только, нужен ли ему кадр, смертельный для носителя. Работает только у черты с
    /// полем остатка. Изменяемых полей у наследника быть не должно: экземпляр общий для всех пешек с этим баффом.
    /// Наследники — только в этом пакете.
    /// </remarks>
    [Serializable]
    public abstract class BuffReaction : GameReaction
    {
        private protected BuffReaction()
        {
        }

        /// <summary>Источник — любой: волны хода ставит Наблюдатель, удар — любая пешка</summary>
        public sealed override Type SourceType => null;

        /// <summary>Цели — любые: свой носитель среди них отбирается при ответе</summary>
        public sealed override Type TargetType => null;

        /// <summary>
        /// Отвечает и на кадр, после которого у носителя 0 здоровья, — для реакции, которая может это изменить. По
        /// умолчанию нет
        /// </summary>
        private protected virtual bool AnswersFatalFrame => false;

        /// <summary>Закрытый отбор: чужой кадр, погашенный бафф и погибший носитель — ничего</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        protected sealed override void Respond(in ReactionContext context, TraitInstance own)
        {
            var owner = (ExamplePawn)own.Owner;
            if (!context.Metadata.ActualTargets.Contains(owner) || BuffStateController.IsExtinguished(own) ||
                owner.IsDead() && !AnswersFatalFrame)
                return;
            RespondForOwner(in context, own, owner);
        }

        /// <summary>Ответ на кадр, в котором носитель — цель</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф, не погашен</param>
        /// <param name="owner">Его носитель; жив, если реакция не отвечает на смертельный кадр</param>
        private protected abstract void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner);
    }
}
