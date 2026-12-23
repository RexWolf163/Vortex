using System;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    /// <summary>
    /// Стратегия совмещения — реакция сверки баффа. До наследника доходит только корневой кадр надевания
    /// (<c>base.apply</c>) черты на свою пешку, в любой фазе, включая рождение; шагу <see cref="Decide"/> передаются
    /// новичок и своя черта.
    /// </summary>
    /// <remarks>
    /// Отбор кадров закрыт: наследник его не переопределяет. Хозяин реакции — черта; другой носитель — громкий отказ.
    /// Новичок — черта-призрак, исполнитель корня надевания; надевание носителя, который не черта, стратегия
    /// пропускает. Своя черта новичком не бывает: сверку дают только действующие черты. Решение — только по составу
    /// черт пешки (<c>context.OwnerPawn.Carriers</c>) и новичку, не по значениям параметров. Стоит только в списке
    /// сверки баффа; приоритет — не меньше 1. Требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract partial class StackingStrategy : TraitReaction
    {
        /// <summary>Решение о новичке на своей пешке</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="newcomer">Новичок — надеваемая черта (призрак)</param>
        /// <param name="own">Своя черта — хозяин реакции</param>
        protected abstract void Decide(in ReactionContext context, TraitInstance newcomer, TraitInstance own);
    }
}
