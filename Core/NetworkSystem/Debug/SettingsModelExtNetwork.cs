namespace Vortex.Core.SettingsSystem.Model
{
    /// <summary>
    /// Partial-расширение <see cref="SettingsModel"/> от пакета NetworkSystem.
    /// Подключается к сборке <c>ru.vortex.settings</c> через <c>ru.vortex.settings.asmref</c>.
    /// </summary>
    public partial class SettingsModel
    {
        /// <summary>
        /// Подробные логи сети (ход запросов). Зеркало <c>DebugSettings.NetworkDebugMode</c>: заполняется
        /// по совпадению имён и уже учитывает общий <c>DebugMode</c>.
        /// </summary>
        public bool NetworkDebugMode { get; private set; }
    }
}
