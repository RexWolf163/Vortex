using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Режим работы системы и признак паузы. Пишет внешний владелец (игровой контроллер, бой, система паузы)
    /// операциями ядра; допустимость видов обращения по режиму решает расчёт действия, не этот тип. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Запись извне — расширения контроллера режима (<c>SetMode</c>, <c>SetPaused</c>) с проверками. Переход
    /// <see cref="Mode"/> Idle ↔ Бой делает только операция границы боя внутренней операцией границы контроллера режима
    /// (<c>SetBattleBoundaryMode</c>).
    /// </remarks>
    public sealed class SystemState
    {
        /// <summary>Режим работы системы</summary>
        public SystemMode Mode { get; internal set; }

        /// <summary>Пауза — признак поверх Боя и Idle</summary>
        public bool Paused { get; internal set; }
    }
}
