namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Состояние экрана результата боя (<see cref="BattleResultHandler"/>). Порядок значений = порядок состояний свитчера
    /// </summary>
    public enum BattleResultState
    {
        /// <summary>
        /// Результата нет: бой не завершён или последний удар ещё доигрывается
        /// </summary>
        None,

        /// <summary>
        /// Победа
        /// </summary>
        Win,

        /// <summary>
        /// Поражение
        /// </summary>
        Fail,

        /// <summary>
        /// Бой отказал: причина в логе. Закрыть его можно только вместе с игрой
        /// </summary>
        Fault,
    }
}
