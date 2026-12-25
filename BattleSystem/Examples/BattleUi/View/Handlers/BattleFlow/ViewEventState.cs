namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Состояние свитчера по событиям боя (<see cref="ViewEventSwitcher"/>) — номер состояния свитчера
    /// </summary>
    public enum ViewEventState
    {
        /// <summary>
        /// По умолчанию: включение, сборка боя заново, сброс
        /// </summary>
        Default,

        /// <summary>
        /// Начался ход бойца игрока
        /// </summary>
        PlayerTurnStart,

        /// <summary>
        /// Начался ход бойца ИИ
        /// </summary>
        AITurnStart,

        /// <summary>
        /// Атака бойца ИИ началась на его пешке
        /// </summary>
        AIAttackStart,

        /// <summary>
        /// Удар нанёс урон бойцу стороны игрока
        /// </summary>
        PlayerPawnsDamaged,

        /// <summary>
        /// Удар нанёс урон бойцу стороны ИИ
        /// </summary>
        AIPawnsDamaged,
    }
}
