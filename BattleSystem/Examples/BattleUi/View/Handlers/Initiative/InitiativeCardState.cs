namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Initiative
{
    /// <summary>
    /// Состояние карточки ленты инициативы
    /// </summary>
    public enum InitiativeCardState
    {
        /// <summary>
        /// Боец ходит сейчас
        /// </summary>
        Active,

        /// <summary>
        /// Боец ждёт своего хода (или уже сходил)
        /// </summary>
        Wait,

        /// <summary>
        /// Боец выбыл (HP ≤ 0)
        /// </summary>
        Knockout,
    }
}
