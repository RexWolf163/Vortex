using System;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    public abstract partial class StackingStrategy
    {
        /// <summary>
        /// Закрытый отбор корня надевания: фактическая цель — не своя пешка — выход; исполнитель корня — не черта
        /// (носитель подключён в обход черт) — выход; иначе шаг наследника с новичком и своей чертой. Вид кадра
        /// (<c>base.apply</c>) до этого отобрала база по правилу списка сверки; фаза не проверяется
        /// </summary>
        /// <param name="context">Вход реакции основы</param>
        /// <exception cref="InvalidOperationException">Хозяин реакции — не черта</exception>
        protected sealed override void React(in ReactionContext context)
        {
            if (!IsOwnPawnTarget(in context))
                return;
            if (context.Metadata.Executor is not TraitInstance newcomer)
                return;
            Decide(in context, newcomer, TraitReactionOwner.Require(in context, this));
        }

        /// <summary>Своя пешка — среди фактических целей корня</summary>
        /// <param name="context">Вход реакции основы</param>
        private static bool IsOwnPawnTarget(in ReactionContext context)
        {
            var targets = context.Metadata.ActualTargets;
            if (targets == null)
                return false;
            foreach (var target in targets)
                if (ReferenceEquals(target, context.OwnerPawn))
                    return true;
            return false;
        }
    }
}
