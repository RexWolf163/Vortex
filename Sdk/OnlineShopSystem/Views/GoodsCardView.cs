using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Controllers;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.StateSwitcher;
using Vortex.Unity.UI.UIComponents;
#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.OnlineShopSystem.Views
{
    /// <summary>
    /// Карточка товара на витрине (на префабе элемента Pool): название, иконка, цена, состояние и покупка.
    /// </summary>
    /// <remarks>
    /// Кнопку «Купить» и пометку «Куплено» показывает вёрстка по состоянию товара. Пока идёт другая покупка, состояние
    /// товара не меняется: кнопку в это время гасит вёрстка по <see cref="OnlineShopState"/>.
    /// </remarks>
    public sealed class GoodsCardView : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, AutoLink, Tooltip("Элемент Pool: источник товара.")]
        private PoolItem item;

        [SerializeField, Tooltip("Название товара.")]
        private UIComponent title;

        [SerializeField, Tooltip("Описание товара; можно не задавать.")]
        private UIComponent description;

        [SerializeField, Tooltip("Иконка товара.")]
        private UIComponent icon;

#if UNITY_EDITOR
        [InfoBox(ReadyTextCheck.Message, InfoMessageType.Error, nameof(IsPriceLocalized))]
#endif
        [SerializeField, Tooltip("Цена строкой площадки; пока цены нет — пусто. Локализация у компонента выключена.")]
        private UIComponent price;

        [SerializeField, Tooltip("Кнопка «Купить».")]
        private UIComponent buy;

        [SerializeField, StateSwitcher(typeof(GoodsSaleState)), Tooltip("Продаётся ли товар.")]
        private UIStateSwitcher state;

        private OnlineGoods _goods;

        private void OnEnable()
        {
            // Элемент Pool создан до связывания — данных ещё нет; с данными Pool включит его снова
            _goods = item.GetData<OnlineGoods>();
            if (_goods == null)
                return;

            title.SetText(_goods.Name);
            if (description != null)
                description.SetText(_goods.Description);
            icon.SetSprite(_goods.Icon);
            buy.SetAction(Buy);

            OnlineShopBus.OnRightsChanged += Refresh;
            OnlineShopBus.OnPricesChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_goods == null)
                return;

            OnlineShopBus.OnRightsChanged -= Refresh;
            OnlineShopBus.OnPricesChanged -= Refresh;
            buy.SetAction(null);
            _goods = null;
        }

        private void Refresh()
        {
            price.SetText(OnlineShopBus.GetPrice(_goods.Guid)?.Formatted ?? string.Empty);
            state.Set(GoodsSaleRules.GetState(_goods, out _));
        }

        private void Buy() => OnlineShopBus.Buy(_goods.Guid);

#if UNITY_EDITOR
        /// <summary>Самопроверка карточки: цена выводится готовой строкой, без перевода</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            ReadyTextCheck.Collect(price, nameof(price), issues);
            return issues;
        }

        private bool IsPriceLocalized() => ReadyTextCheck.IsLocalized(price);
#endif
    }
}
