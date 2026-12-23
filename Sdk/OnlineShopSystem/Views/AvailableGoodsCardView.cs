using System.Globalization;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Handlers;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;
using Vortex.Unity.UI.UIComponents;
#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.OnlineShopSystem.Views
{
    /// <summary>
    /// Карточка неполученного товара (на префабе элемента Pool): название, иконка, сколько применений доступно.
    /// </summary>
    /// <remarks>Получает товар <see cref="GoodsReceiveHandler"/>, поставленный на ту же карточку.</remarks>
    public sealed class AvailableGoodsCardView : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, AutoLink, Tooltip("Элемент Pool: источник товара.")]
        private PoolItem item;

        [SerializeField, Tooltip("Название товара.")]
        private UIComponent title;

        [SerializeField, Tooltip("Иконка товара.")]
        private UIComponent icon;

#if UNITY_EDITOR
        [InfoBox(ReadyTextCheck.Message, InfoMessageType.Error, nameof(IsCountLocalized))]
#endif
        [SerializeField, Tooltip("Сколько применений доступно. Локализация у компонента выключена.")]
        private UIComponent count;

        private OnlineGoods _goods;

        private void OnEnable()
        {
            // Элемент Pool создан до связывания — данных ещё нет; с данными Pool включит его снова
            _goods = item.GetData<OnlineGoods>();
            if (_goods == null)
                return;

            title.SetText(_goods.Name);
            icon.SetSprite(_goods.Icon);
            OnlineShopBus.OnAvailableChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_goods == null)
                return;

            OnlineShopBus.OnAvailableChanged -= Refresh;
            _goods = null;
        }

        // Товара в списке уже нет — карточку уберёт вьюшка, показывать на ней ноль незачем
        private void Refresh()
        {
            var available = OnlineShopBus.Available.CountOf(_goods.Guid);
            if (available > 0)
                count.SetText(available.ToString(CultureInfo.InvariantCulture));
        }

#if UNITY_EDITOR
        /// <summary>Самопроверка карточки: число выводится готовой строкой, без перевода</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            ReadyTextCheck.Collect(count, nameof(count), issues);
            return issues;
        }

        private bool IsCountLocalized() => ReadyTextCheck.IsLocalized(count);
#endif
    }
}
