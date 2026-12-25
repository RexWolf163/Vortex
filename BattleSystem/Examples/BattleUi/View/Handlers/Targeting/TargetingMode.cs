namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Targeting
{
    /// <summary>
    /// Режим целеуказания для отображения (<see cref="TargetingModeHandler"/>): какая сторона — цель выбранной способности
    /// </summary>
    public enum TargetingMode
    {
        /// <summary>
        /// Цель не требуется: режима «указание цели» нет
        /// </summary>
        None,

        /// <summary>
        /// Цель — сторона противника (Enemy, AllEnemies)
        /// </summary>
        Enemy,

        /// <summary>
        /// Цель — своя сторона (Ally, AllAllies, Self)
        /// </summary>
        Ally,

        /// <summary>
        /// Цель — любая сторона. Задел: такого типа цели способности пока нет
        /// </summary>
        Any,
    }
}
