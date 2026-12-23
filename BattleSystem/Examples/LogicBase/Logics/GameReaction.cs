using System;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Logics
{
    /// <summary>
    /// Игровая реакция — реакция черты образца на игровой кадр. Кадры подготовки пешки (<c>base.init</c>) и кадры фазы
    /// рождения до наследника не доходят; остальные кадры объявленных видов передаются шагу <see cref="Respond"/>
    /// вместе со своей чертой.
    /// </summary>
    /// <remarks>
    /// Отбор кадров закрыт: наследник его не переопределяет. Хозяин реакции — черта; другой носитель — громкий отказ.
    /// Решать, отвечать ли на мёртвый или обезличенный источник (Наблюдатель), — забота наследника. Приоритет реакции —
    /// не меньше 1. Требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract partial class GameReaction : TraitReaction
    {
        /// <summary>Реакция на отобранный игровой кадр</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя черта — хозяин реакции</param>
        protected abstract void Respond(in ReactionContext context, TraitInstance own);
    }
}
