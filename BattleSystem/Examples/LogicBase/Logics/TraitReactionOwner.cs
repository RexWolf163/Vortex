using System;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    /// <summary>
    /// Хозяин реакции семейства — черта: единственное место правила для закрытых отборов кадров обоих семейств.
    /// </summary>
    internal static class TraitReactionOwner
    {
        /// <summary>Своя черта — хозяин реакции</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="reaction">Реакция — для текста отказа</param>
        /// <exception cref="InvalidOperationException">
        /// Хозяин реакции — не черта (носитель подключён в обход черт)
        /// </exception>
        internal static TraitInstance Require(in ReactionContext context, TraitReaction reaction)
        {
            if (context.Owner is TraitInstance own)
                return own;
            throw new InvalidOperationException(
                $"Реакция черты {reaction.GetType().Name}: хозяин {context.Owner} — не черта.");
        }
    }
}
