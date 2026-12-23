namespace Vortex.Core.ImpactWaveSystem.Model.Enums
{
    /// <summary>Итог корня — цепочки, запущенной одним внешним запросом.</summary>
    public enum RootStatus
    {
        /// <summary>
        /// Статус ещё не присвоен: бывает только у недостроенного лога.
        /// В выданном логе не встречается — такой лог означает внутреннюю ошибку оркестратора.
        /// </summary>
        None = 0,

        /// <summary>Цепочка разрешена до конца.</summary>
        Completed = 1,

        /// <summary>Цепочка прервана целиком: превышен лимит глубины, ширины или числа кадров.</summary>
        LimitExceeded = 2,

        /// <summary>Корень отменён токеном прерывания — в очереди или на границе кадров.</summary>
        Cancelled = 3
    }
}
