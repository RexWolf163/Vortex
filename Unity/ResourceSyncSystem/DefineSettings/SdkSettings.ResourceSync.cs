using UnityEngine;
using Vortex.Sdk.SdkSettingsSystem.Attribute;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.SdkSettingsSystem
{
    /// <summary>
    /// Часть <see cref="SdkSettings"/> пакета обновления ресурсов с сервера. Файл входит в сборку SdkSettings
    /// (через <c>.asmref</c>), поэтому тоггл виден и при выключенном пакете.
    /// </summary>
    public partial class SdkSettings
    {
        /// <summary>
        /// Включение пакета обновления ресурсов: задаёт дефайн <c>USING_VORTEX_RESOURCE_SYNC</c>, которым закрыты
        /// файлы пакета (<c>#if</c>). Имя поля — формат ассета настроек.
        /// </summary>
        [SerializeField, ToggleButton(isSingleButton: true)] [DefineSymbol("USING_VORTEX_RESOURCE_SYNC")]
        private bool resourceSyncSdk;
    }
}
