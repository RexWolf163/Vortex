#if USING_VORTEX_RESOURCE_SYNC
namespace Vortex.Core.SettingsSystem.Model
{
    /// <summary>
    /// Partial-расширение <see cref="SettingsModel"/> от пакета ResourceSyncSystem.
    /// Подключается к сборке <c>ru.vortex.settings</c> через <c>ru.vortex.settings.asmref</c>.
    /// </summary>
    public partial class SettingsModel
    {
        /// <summary>
        /// Подробные логи обновления ресурсов. Зеркало <c>DebugSettings.ResourceSyncDebugMode</c>: заполняется
        /// по совпадению имён (буква в букву) и уже учитывает общий <c>DebugMode</c>. Ошибки пишутся всегда.
        /// </summary>
        public bool ResourceSyncDebugMode { get; private set; }
    }
}
#endif
