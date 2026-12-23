using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Controllers;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;

namespace Vortex.Sdk.OnlineShopSystem.Views
{
    /// <summary>
    /// Витрина: по элементу Pool на товар каталога, кроме снятых с продажи и настроенных с ошибкой. Порядок — как в
    /// каталоге: по имени файла товара.
    /// </summary>
    /// <remarks>
    /// Данные элемента — сам товар; карточка — <see cref="GoodsCardView"/>. Набор за запуск не меняется: событие прав нужно
    /// витрине, открытой раньше, чем наполнился каталог.
    /// </remarks>
    public sealed class GoodsShowcaseView : MonoBehaviour
    {
        [SerializeField, AutoLink, Tooltip("Pool карточек: элемент — префаб с GoodsCardView.")]
        private Pool pool;

        private void OnEnable()
        {
            OnlineShopBus.OnRightsChanged += Schedule;
            Schedule();
        }

        private void OnDisable()
        {
            OnlineShopBus.OnRightsChanged -= Schedule;
            TimeController.RemoveCall(this);
            pool.Clear();
        }

        // Не сразу: при первом включении Pool мог ещё не проснуться, а просыпаясь, он забывает свои элементы
        private void Schedule() => TimeController.Accumulate(Fill, this);

        private void Fill()
        {
            foreach (var goods in OnlineShopBus.Goods)
                if (GoodsSaleRules.IsOnShowcase(goods))
                    pool.AddItem(goods, false);
        }
    }
}
