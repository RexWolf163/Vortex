using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Controllers;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.EditorTools.Attributes;
#if UNITY_EDITOR
using Vortex.Sdk.OnlineShopSystem.Presets;
#endif

namespace Vortex.Sdk.OnlineShopSystem.Handlers
{
    /// <summary>
    /// Получение купленного: сам при включении или по вызову <see cref="Receive"/> от кнопки.
    /// </summary>
    /// <remarks>
    /// Автоматический помнит, по каким товарам он ещё не выдал. Товар становится ожидающим при включении хэндлера и когда
    /// доступного по нему стало больше (новая покупка, возврат незаписанного после загрузки сейва), а перестаёт — когда
    /// получать нечего, а в режиме «одно применение» — и после выдачи одного. Поэтому сама по себе загрузка сейва
    /// выданное не повторяет. Не выданное из-за нехватки места ждёт следующего изменения доступного, новой игры или
    /// загрузки: об освободившемся месте хэндлер не узнаёт.
    /// </remarks>
    public sealed class GoodsReceiveHandler : MonoBehaviour
    {
        [SerializeField, InfoBox("$GetNote"), ToggleButton]
        [Tooltip("Получать самому, без кнопки. При потолке применений больше 1 каждое включение хэндлера тратит применение.")]
        private bool isAutomatic;

        [SerializeField, Tooltip("Сколько применений каждого товара получить за один раз.")]
        private ReceiveAmount amount = ReceiveAmount.One;

        [SerializeField, Tooltip("Какой товар получать.")]
        private ReceiveTarget target = ReceiveTarget.FromCard;

        [SerializeField, ShowIf(nameof(target), ReceiveTarget.Selected), ValueSelector("$GetGoodsOptions")]
        private string itemGuid;

        [SerializeField, ShowIf(nameof(target), ReceiveTarget.FromCard), ClassFilter(typeof(IDataStorage)), AutoLink]
        [Tooltip("Источник товара: элемент Pool, на котором стоит карточка.")]
        private MonoBehaviour card;

        /// <summary>Доступное при последней проверке: guid товара → число</summary>
        private readonly Dictionary<string, int> _seen = new();

        /// <summary>Товары, по которым автоматическая выдача ещё должна пройти</summary>
        private readonly HashSet<string> _waiting = new();

        /// <summary>Получить сейчас: для кнопки</summary>
        public void Receive()
        {
            var items = GetItems();
            if (items.Count > 0)
                OnlineShopBus.Receive(items, amount);
        }

        private void OnEnable()
        {
            if (!isAutomatic)
                return;

            _seen.Clear();
            _waiting.Clear();
            OnlineShopBus.OnAvailableChanged += Schedule;
            GameController.OnNewGame += Schedule;
            GameController.OnLoadGame += Schedule;
            Schedule();
        }

        private void OnDisable()
        {
            if (!isAutomatic)
                return;

            OnlineShopBus.OnAvailableChanged -= Schedule;
            GameController.OnNewGame -= Schedule;
            GameController.OnLoadGame -= Schedule;
            TimeController.RemoveCall(this);
        }

        // Один раз на кадр и после чужих обработчиков: на событии новой игры другие системы ещё сбрасывают своё состояние
        private void Schedule() => TimeController.Accumulate(ReceiveWaiting, this);

        private void ReceiveWaiting()
        {
            UpdateWaiting();
            if (_waiting.Count == 0 || !ReceiveSession.IsActive)
                return;

            OnlineShopBus.Receive(new List<string>(_waiting), amount);

            // «Все» выдано, только когда ничего не осталось, — это проверит UpdateWaiting
            if (amount == ReceiveAmount.One)
                _waiting.RemoveWhere(guid => OnlineShopBus.Available.CountOf(guid) < _seen[guid]);
            UpdateWaiting();
        }

        /// <summary>Доступного стало больше — товар ждёт выдачи, ничего не осталось — не ждёт</summary>
        private void UpdateWaiting()
        {
            var current = new Dictionary<string, int>();
            foreach (var guid in GetItems())
                current[guid] = OnlineShopBus.Available.CountOf(guid);

            _waiting.RemoveWhere(guid => !current.TryGetValue(guid, out var count) || count == 0);
            foreach (var pair in current)
                if (pair.Value > (_seen.TryGetValue(pair.Key, out var seen) ? seen : 0))
                    _waiting.Add(pair.Key);

            _seen.Clear();
            foreach (var pair in current)
                _seen.Add(pair.Key, pair.Value);
        }

        private List<string> GetItems()
        {
            var items = new List<string>();
            switch (target)
            {
                case ReceiveTarget.Selected:
                    items.Add(itemGuid);
                    break;
                case ReceiveTarget.FromCard:
                    // Элемент Pool без данных — обычное состояние до связывания
                    var goods = ((IDataStorage)card).GetData<OnlineGoods>();
                    if (goods != null)
                        items.Add(goods.Guid);
                    break;
                case ReceiveTarget.AllAvailable:
                    foreach (var available in OnlineShopBus.Available)
                        items.Add(available.ItemGuid);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, "Неизвестная цель получения.");
            }

            return items;
        }

#if UNITY_EDITOR
        private static Dictionary<string, string> GetGoodsOptions() => OnlineGoodsFinder.GetOptions();

        private string GetNote()
        {
            var when = isAutomatic
                ? "Сам: при включении и когда доступного стало больше"
                : "По вызову Receive от кнопки";
            var what = target switch
            {
                ReceiveTarget.Selected => "выбранный товар",
                ReceiveTarget.FromCard => "товар карточки",
                ReceiveTarget.AllAvailable => "все доступные товары",
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Неизвестная цель получения.")
            };
            var howMany = amount switch
            {
                ReceiveAmount.One => "по одному применению",
                ReceiveAmount.All => "все доступные применения",
                _ => throw new ArgumentOutOfRangeException(nameof(amount), amount, "Неизвестный режим получения.")
            };
            return $"{when} — {what}, {howMany}.";
        }
#endif
    }
}
