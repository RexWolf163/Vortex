namespace Vortex.BattleSystem.ImpactRules.Abstractions
{
    /// <summary>
    /// Приёмник фактов расчёта. Формат фактов задают потребители (отчёт, журнал боя); основа пишет свою типизированную
    /// запись <see cref="Model.TargetUnavailableFact"/>.
    /// </summary>
    public interface IFactSink
    {
        /// <summary>Принять факт</summary>
        /// <param name="fact">Факт</param>
        /// <remarks>
        /// Вызывается из логики, внутри её кадра: команда пешки, поставленная синхронно из приёмника или его
        /// подписчиков, продолжает цепочку подписей этого кадра (попадает под предел цепочки и проверку подписей).
        /// </remarks>
        void Record(object fact);
    }
}
