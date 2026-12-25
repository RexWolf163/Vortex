namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.FighterList
{
    /// <summary>
    /// Состояние карточки персонажа в списке (<see cref="FighterCardList"/>)
    /// </summary>
    public enum FighterCardState
    {
        /// <summary>
        /// Боец ходит сейчас
        /// </summary>
        Active,

        /// <summary>
        /// Боец не ходит
        /// </summary>
        Wait,

        /// <summary>
        /// Боец выбыл (HP ≤ 0)
        /// </summary>
        Knockout,
    }
}
