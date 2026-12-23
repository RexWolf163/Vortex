using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
#if UNITY_EDITOR
using Vortex.Sdk.OnlineShopSystem.Presets;
#endif

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>
    /// Есть ли у игрока выбранный постоянный товар (<see cref="OnlineShopBus.IsOwned"/>) — переключателю вёрстки:
    /// <c>On</c> — есть, <c>Off</c> — нет или модуль ещё не готов.
    /// </summary>
    public sealed class GoodsGateHandler : MonoBehaviour
    {
        [SerializeField, ValueSelector("$GetGoodsOptions"), Tooltip("Постоянный товар, например дополнение игры.")]
        private string itemGuid;

        [SerializeField, StateSwitcher(typeof(SwitcherState)), AutoLink]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            OnlineShopBus.OnRightsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => OnlineShopBus.OnRightsChanged -= Refresh;

        private void Refresh() =>
            switcher.Set(OnlineShopBus.IsOwned(itemGuid) ? SwitcherState.On : SwitcherState.Off);

#if UNITY_EDITOR
        private static Dictionary<string, string> GetGoodsOptions() => OnlineGoodsFinder.GetPermanentOptions();
#endif
    }
}
