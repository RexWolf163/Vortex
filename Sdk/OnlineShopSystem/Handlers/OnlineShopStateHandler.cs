using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>
    /// Состояние последней покупки (<see cref="OnlineShopBus.State"/>) — переключателю вёрстки. Что показать и когда
    /// отпустить игрока, решает вёрстка; пока покупка идёт, кнопки «Купить» гасит тоже она.
    /// </summary>
    public sealed class OnlineShopStateHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(OnlineShopState)), AutoLink]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            OnlineShopBus.OnPaymentChanged += OnPaymentChanged;
            Refresh();
        }

        private void OnDisable() => OnlineShopBus.OnPaymentChanged -= OnPaymentChanged;

        private void OnPaymentChanged(PaymentWaiting payment) => Refresh();

        private void Refresh() => switcher.Set(OnlineShopBus.State);
    }
}
