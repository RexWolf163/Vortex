namespace Vortex.Core.SettingsSystem.Model
{
    /// <summary>
    /// Partial-расширение <see cref="SettingsModel"/> от пакета Choreography.
    /// Подключается к сборке <c>ru.vortex.settings</c> через <c>ru.vortex.settings.asmref</c>.
    /// </summary>
    public partial class SettingsModel
    {
        /// <summary>
        /// Метрики синхронизации хореографии. Зеркало <c>DebugSettings.ChoreographyDebugMode</c>: заполняется
        /// по совпадению имён и уже учитывает общий <c>DebugMode</c>.
        /// </summary>
        public bool ChoreographyDebugMode { get; private set; }
    }
}
