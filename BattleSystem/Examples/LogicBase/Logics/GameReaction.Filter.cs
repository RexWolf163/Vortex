using System;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    public abstract partial class GameReaction
    {
        /// <summary>
        /// Закрытый отбор кадров: кадр подготовки пешки и кадр фазы рождения — выход; иначе шаг наследника со своей
        /// чертой. Виды кадра до этого отобрала база по списку пресета
        /// </summary>
        /// <param name="context">Вход реакции основы</param>
        /// <exception cref="InvalidOperationException">Хозяин реакции — не черта</exception>
        protected sealed override void React(in ReactionContext context)
        {
            if (string.Equals(context.Metadata.CallKind, CallKinds.Init, StringComparison.Ordinal))
                return;
            if (ExampleRosterPhases.Birth.Equals(context.Metadata.Phase))
                return;
            Respond(in context, TraitReactionOwner.Require(in context, this));
        }
    }
}
