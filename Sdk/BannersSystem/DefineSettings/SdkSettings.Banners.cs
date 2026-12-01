using UnityEngine;
using Vortex.Sdk.SdkSettingsSystem.Attribute;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.SdkSettingsSystem
{
    public partial class SdkSettings
    {
        /// <summary>
        /// Тумблер пакета баннеров: управляет define-символом USING_VORTEX_BANNERS.
        /// Файл компилируется в сборку SdkSettings (через asmref), а не в сборку пакета — поэтому тумблер
        /// доступен и при выключенном пакете, чью сборку define-символ вырезает целиком.
        /// Имя поля — часть формата ассета.
        /// </summary>
        [SerializeField, ToggleButton(isSingleButton: true)] [DefineSymbol("USING_VORTEX_BANNERS")]
        private bool bannersSdk;
    }
}
