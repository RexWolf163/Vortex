#if USING_VORTEX_ITEMS && USING_VORTEX_SHOP
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Sdk.InventorySystem.Controllers;
using Vortex.Sdk.ItemsSystem.Model;
using Vortex.Sdk.ShopSystem.Model;
using Vortex.Sdk.ShopSystem.Model.Logics;
using Vortex.Unity.DatabaseSystem.Attributes;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.ShopSystem.InventoryBridge
{
    /// <summary>
    /// Выдача купленного предмета в торгующий инвентарь. Товар — предмет из БД (пресет предмета),
    /// выдаётся в количестве <see cref="amount"/> на пачку с учётом множителя запрошенных пачек.
    /// Инвентарь-получатель резолвится через <see cref="TradingInventory"/>, поэтому логика не знает,
    /// чей это инвентарь.
    /// </summary>
    [Serializable, InfoBox("Выдача купленного предмета в торгующий инвентарь.")]
    public class AddToInventoryDelivery : DeliveryLogic
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, DbRecord(typeof(ItemModel), RecordTypes.MultiInstance)]
        private string itemGuid;

        [SerializeField, Min(1)] private int amount = 1;

        public override int GetCount() => amount;

        public override string GetItemGuid() => itemGuid;

        /// <summary>
        /// Выдать можно, если предмет есть в БД, торгующий инвентарь разрешился И в него влезает
        /// выдаваемое количество. Предмет не выбран или его нет в БД — отказ до оплаты с ошибкой в лог.
        /// Вместимость проверяется тихой пробой (<c>CanAdd</c>: без создания реального предмета, без
        /// события и без сдвига оси) по верификаторам инвентаря.
        ///
        /// Проверка идёт по текущему состоянию инвентаря, то есть валюта, которой ещё не заплачено,
        /// занимает своё место. Если платят предметами из того же инвентаря и на момент проверки
        /// массы/объёма не хватает, покупка отклоняется до оплаты — это стандартная механика «нет
        /// места», а не баг: игрок сперва освобождает место, потом покупает.
        /// </summary>
        public override bool CanDelivery(string guid, int count)
        {
            if (!HasItem(guid))
                return false;

            var inventory = TradingInventory.GetInventory();
            return inventory != null && inventory.CanAdd(itemGuid, (long)amount * count);
        }

        /// <summary>
        /// Совместная проверка в наборе: партии, уже заявленные в тот же торгующий инвентарь другими
        /// элементами, проверяются вместе с этой (<c>CanAddAll</c>) — элементы делят одно место, а не
        /// проверяются каждый против нетронутого инвентаря. При успехе своя партия дописывается в резерв.
        /// </summary>
        public override bool CanDelivery(string guid, int count, DeliveryReservation reservation)
        {
            if (!HasItem(guid))
                return false;

            var inventory = TradingInventory.GetInventory();
            if (inventory == null)
                return false;

            var claimed = reservation.Claims<List<(string PresetGuid, long Amount)>>(inventory);
            var batches = new List<(string PresetGuid, long Amount)>(claimed) { (itemGuid, (long)amount * count) };
            if (!inventory.CanAddAll(batches))
                return false;

            claimed.Add((itemGuid, (long)amount * count));
            return true;
        }

        public override bool MakeDelivery(ShopOperation operation)
        {
            var inventory = TradingInventory.GetInventory(operation);
            if (inventory == null)
                return false;

            var total = (long)amount * operation.RequestedCount;
            operation.BuyValue = total;
            return inventory.AddCount(itemGuid, total);
        }

        /// <summary>
        /// Есть ли в БД выдаваемый предмет. Без этой проверки на месте отсутствующего инвентарь принял бы
        /// пустой предмет, и покупка считалась бы выданной.
        /// </summary>
        /// <param name="guid">Guid товара — для сообщения</param>
        private bool HasItem(string guid)
        {
            if (string.IsNullOrEmpty(itemGuid))
            {
                Debug.LogError($"[AddToInventoryDelivery] Товар {guid}: предмет не выбран — выдавать нечего.");
                return false;
            }

            if (Database.GetNewRecord<ItemModel>(itemGuid) != null)
                return true;

            Debug.LogError($"[AddToInventoryDelivery] Товар {guid}: предмета {itemGuid} нет в БД — выдавать нечего.");
            return false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка логики: предмет выбран. Сама логика — не корень обхода, проверку вызывает владелец ассета
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (string.IsNullOrEmpty(itemGuid))
                issues.Add(new SelfCheckIssue(nameof(itemGuid), SelfCheckIssueKind.Error,
                    "предмет не выбран: выдавать нечего."));
            return issues;
        }
#endif
    }
}
#endif
