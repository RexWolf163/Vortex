#if UNITY_EDITOR
namespace Vortex.Unity.DataTestsSystem.SelfCheck
{
    /// <summary>
    /// Вид замечания самопроверки; по нему выбирается категория в отчёте.
    /// </summary>
    public enum SelfCheckIssueKind
    {
        /// <summary>Поломка данных.</summary>
        Error,

        /// <summary>Подозрительно, но может быть намеренным.</summary>
        Warning,

        /// <summary>Проверку нельзя выполнить: не хватает данных для контекста (например, связанный объект не найден).</summary>
        NoContext
    }
}
#endif
