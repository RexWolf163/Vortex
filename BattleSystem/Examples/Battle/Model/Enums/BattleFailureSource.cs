namespace Vortex.BattleSystem.Examples.Battle.Model.Enums
{
    /// <summary>
    /// Откуда пришла причина остановки боя в «Отказ». Причина есть только в «Отказе», поэтому «нет причины» здесь не
    /// выражается: 0 вне набора, значение по умолчанию — ошибка заполнения.
    /// </summary>
    /// <remarks>Номера не менять, новые значения — только в конец. В сохранение не попадает.</remarks>
    public enum BattleFailureSource
    {
        /// <summary>Сбой ImpactWave: исключение капсулы или реакции; исключение — причина сбоя ImpactWave</summary>
        ImpactWaveFault = 1,

        /// <summary>Сторож времени: ImpactWave занят без простоя дольше заданного времени</summary>
        Watchdog = 2,

        /// <summary>Исключение в контуре боя: в действии боя или в вызванном им чужом коде</summary>
        BattleException = 3,

        /// <summary>Сообщение дочерней системы: операция перевода в «Отказ»</summary>
        ChildSystem = 4,

        /// <summary>Мягкий отказ загрузки из сохранения</summary>
        SaveLoadFailure = 5
    }
}
