using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>
    /// Есть ли у игрока хотя бы один постоянный товар каталога — переключателю вёрстки: <c>On</c> — есть, <c>Off</c> —
    /// нет или модуль ещё не готов. Об одном выбранном товаре — <see cref="GoodsGateHandler"/>.
    /// </summary>
    public sealed class GoodsAnyGateHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(SwitcherState)), AutoLink]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            OnlineShopBus.OnRightsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => OnlineShopBus.OnRightsChanged -= Refresh;

        private void Refresh() => switcher.Set(IsAnyOwned() ? SwitcherState.On : SwitcherState.Off);

        private static bool IsAnyOwned()
        {
            foreach (var goods in OnlineShopBus.Goods)
                if (goods.Kind == GoodsKind.Permanent && OnlineShopBus.IsOwned(goods.Guid))
                    return true;
            return false;
        }
    }
}
