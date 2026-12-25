namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Targeting
{
    /// <summary>
    /// Ход целеуказания для отображения (<see cref="TargetingProgressHandler"/>)
    /// </summary>
    public enum TargetingProgress
    {
        /// <summary>
        /// Не режим «указание цели»
        /// </summary>
        None,

        /// <summary>
        /// Режим «указание цели», нужно указать цели
        /// </summary>
        Selecting,

        /// <summary>
        /// Режим «указание цели», целей достаточно
        /// </summary>
        Ready,
    }
}
