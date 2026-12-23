namespace Vortex.BattleSystem.ImpactRules.Model.Enums
{
    /// <summary>
    /// Причина типизированной записи «цель недоступна» — законного исхода, при котором капсула пешки выходит без
    /// эффекта. Имена и значения не менять, новые — только в конец.
    /// </summary>
    public enum UnavailableReason
    {
        /// <summary>Причина не заполнена; запись с ней — ошибка</summary>
        None = 0,

        /// <summary>Исполнитель не указан в метаданных</summary>
        ExecutorMissing = 1,

        /// <summary>Исполнитель снят к моменту исполнения</summary>
        ExecutorRemoved = 2,

        /// <summary>
        /// Источник кадра недоступен на момент исполнения — его нет в списке доступных пешек владельца расчёта; почему
        /// — забота владельца
        /// </summary>
        SourceUnavailable = 3,

        /// <summary>Цель недоступна на момент исполнения — её нет в списке доступных пешек</summary>
        TargetUnavailable = 4
    }
}
