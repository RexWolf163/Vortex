using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>Кнопка «Восстановить покупки»: запускает сверку прав со списком оплаченного.</summary>
    public sealed class RestorePurchasesHandler : MonoBehaviour
    {
        /// <summary>Запустить сверку: для кнопки. Причину отказа модуль пишет в лог</summary>
        public void Restore() => OnlineShopBus.RestorePurchases();
    }
}
