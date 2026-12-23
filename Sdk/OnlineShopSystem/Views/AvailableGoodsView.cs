using System.Collections.Generic;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.PoolSystem;

namespace Vortex.Sdk.OnlineShopSystem.Views
{
    /// <summary>
    /// Неполученное: по элементу Pool на товар из списка доступного к получению. Товара с ошибкой настройки в списке нет.
    /// </summary>
    /// <remarks>
    /// Данные элемента — сам товар; карточка — <see cref="AvailableGoodsCardView"/>. Число применений карточка читает сама:
    /// при его изменении она остаётся той же.
    /// </remarks>
    public sealed class AvailableGoodsView : MonoBehaviour
    {
        [SerializeField, AutoLink, Tooltip("Pool карточек: элемент — префаб с AvailableGoodsCardView.")]
        private Pool pool;

        private void OnEnable()
        {
            OnlineShopBus.OnAvailableChanged += Schedule;
            Schedule();
        }

        private void OnDisable()
        {
            OnlineShopBus.OnAvailableChanged -= Schedule;
            TimeController.RemoveCall(this);
            pool.Clear();
        }

        // Не сразу: при первом включении Pool мог ещё не проснуться, а просыпаясь, он забывает свои элементы
        private void Schedule() => TimeController.Accumulate(Fill, this);

        private void Fill()
        {
            var goods = new List<object>();
            foreach (var available in OnlineShopBus.Available)
                goods.Add(OnlineShopBus.GetGoods(available.ItemGuid));

            pool.RemoveByCallback(shown => !goods.Contains(shown));
            foreach (var item in goods)
                pool.AddItem(item, false);
        }
    }
}
