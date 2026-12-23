using System;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.OnlineShopSystem.Bus;

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>
    /// Сколько применений всего можно получить: источник <see cref="IntData"/> для счётчика вёрстки.
    /// </summary>
    public sealed class AvailableCountHandler : MonoBehaviour, IDataStorage
    {
        private IntData _count;

        private IntData Count => _count ??= new IntData(0, this);

        /// <summary>Не вызывается: данные одни на всю жизнь компонента, меняется их значение</summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public T GetData<T>() where T : class => Count as T;

        private void OnEnable()
        {
            OnlineShopBus.OnAvailableChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => OnlineShopBus.OnAvailableChanged -= Refresh;

        private void Refresh()
        {
            var total = 0;
            foreach (var available in OnlineShopBus.Available)
                total += available.Count;
            Count.Set(total, this);
        }
    }
}
