namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Тяжесть категории находки. По ней считается статистика отчёта.
    /// </summary>
    public enum FindingSeverity
    {
        /// <summary>Проверка пройдена.</summary>
        Ok,

        /// <summary>Подозрительно, но может быть намеренным (например, пустая ссылка).</summary>
        Warning,

        /// <summary>Поломка данных.</summary>
        Error
    }
}
