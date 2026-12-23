using UnityEngine;
using Vortex.Sdk.SdkSettingsSystem.Attribute;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.SdkSettingsSystem
{
    public partial class SdkSettings
    {
        /// <summary>
        /// Тумблер пакета покупок за реальные деньги: управляет define-символом USING_VORTEX_ONLINE_SHOP.
        /// Пакет выдаёт товары логиками магазина, поэтому компилируется только вместе с ним: при выключенном
        /// <c>shopSdk</c> его сборки нет, даже если этот тумблер включён.
        /// </summary>
        [SerializeField, ToggleButton(isSingleButton: true)] [DefineSymbol("USING_VORTEX_ONLINE_SHOP")]
        private bool onlineShopSdk;
    }
}
