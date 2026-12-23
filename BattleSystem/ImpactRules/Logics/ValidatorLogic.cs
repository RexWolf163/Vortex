using System;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Логика валидатора — логика слота валидатора в настройках основы: шаг реакции, который основа вызывает
    /// у каждой доступной пешки в конце каждого кадра (приоритет 0). Тип слота отсекает логики черт и способностей.
    /// </summary>
    /// <remarks>
    /// Приоритет логики — 0: его держит самопроверка настроек основы. Шаг капсулы основа у валидатора не вызывает.
    /// Требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract class ValidatorLogic : SlotLogic
    {
        /// <summary>Проверка кадра; вызывает реакция валидатора основы под кадром основы</summary>
        /// <param name="context">Вход реакции: владелец — носитель основы, пешка — проверяемая</param>
        protected internal abstract override void ExecuteReaction(in ReactionContext context);
    }
}
