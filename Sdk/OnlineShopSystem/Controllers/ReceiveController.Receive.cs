using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.ShopSystem.Bus;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Получение: выдача применений логиками магазина, учёт выданного до сейва и просьба сохраниться. Учёт — сразу после
    /// выдачи каждого применения: сбой посередине не отнимает оплаченное.
    /// </summary>
    internal sealed partial class ReceiveController
    {
        /// <summary>Идёт выдача: защищает от получения, вызванного из логики выдачи</summary>
        private bool _isReceiving;

        /// <summary>
        /// Пока шла выдача, началась новая игра или загрузка: выданное осталось в прежней сессии, засчитывать его новой
        /// нельзя
        /// </summary>
        private bool _isSessionReplaced;

        /// <inheritdoc/>
        public int Receive(IReadOnlyList<string> itemGuids, ReceiveAmount amount)
        {
            if (!CanReceive())
                return 0;

            var items = new List<string>(itemGuids.Count);
            foreach (var itemGuid in itemGuids)
                if (items.Contains(itemGuid))
                    Debug.LogError($"{LogTag} Получение: товар «{itemGuid}» в списке повторён, считается один раз.");
                else
                    items.Add(itemGuid);

            return ReceiveItems(items, amount);
        }

        /// <inheritdoc/>
        public int ReceiveAll()
        {
            if (!CanReceive())
                return 0;

            var items = new List<string>();
            foreach (var available in Available)
                items.Add(available.ItemGuid);
            return ReceiveItems(items, ReceiveAmount.All);
        }

        private bool CanReceive()
        {
            if (_isReceiving)
            {
                Debug.LogError($"{LogTag} Получение вызвано изнутри выдачи товара — отклонено.");
                return false;
            }

            if (OnlineShopBus.IsReady && ReceiveSession.IsActive)
                return true;

            Debug.LogWarning(OnlineShopBus.IsReady
                ? $"{LogTag} Получение отклонено: игра не идёт."
                : $"{LogTag} Получение отклонено: модуль не готов.");
            return false;
        }

        private int ReceiveItems(List<string> items, ReceiveAmount amount)
        {
            var total = 0;
            _isReceiving = true;
            _isSessionReplaced = false;
            try
            {
                foreach (var itemGuid in items)
                {
                    if (!CanContinue())
                        break;
                    total += ReceiveItem(itemGuid, amount);
                }
            }
            finally
            {
                _isReceiving = false;
            }

            if (total > 0 && CanContinue())
                GameController.RequestSave();
            return total;
        }

        private bool CanContinue() => !_isSessionReplaced && ReceiveSession.IsActive;

        private int ReceiveItem(string itemGuid, ReceiveAmount amount)
        {
            var goods = OnlineShopBus.Catalog.Find(itemGuid);
            if (goods == null || OnlineShopBus.Catalog.IsBroken(itemGuid))
            {
                Debug.LogError(goods == null
                    ? $"{LogTag} Получение: товара «{itemGuid}» нет в каталоге."
                    : $"{LogTag} Получение: товар «{goods.Name}» настроен с ошибкой, выдать его нельзя.");
                return 0;
            }

            var available = GetAvailableCount(goods);
            if (available == 0)
            {
                Debug.LogWarning($"{LogTag} Получение: по товару «{goods.Name}» получать нечего.");
                return 0;
            }

            var needed = amount == ReceiveAmount.One ? 1 : available;
            var received = 0;
            // Доступное проверяется заново: логика выдачи могла его изменить
            while (received < needed && CanContinue() && GetAvailableCount(goods) > 0 && TryDeliver(goods))
                received++;
            return received;
        }

        private int GetAvailableCount(OnlineGoods goods) => GoodsRightsRules.GetAvailableCount(goods, Rights, _unsaved);

        /// <summary>Выдать одно применение и учесть его</summary>
        private bool TryDeliver(OnlineGoods goods)
        {
            try
            {
                if (!ShopBus.CanDeliver(goods.Guid, goods.Components, 1))
                {
                    Debug.LogWarning($"{LogTag} Получение: для товара «{goods.Name}» не хватает места.");
                    return false;
                }

                if (!ShopBus.Deliver(goods.Guid, goods.Components, 1))
                {
                    Debug.LogError($"{LogTag} Получение: товар «{goods.Name}» не выдан, причина — выше в логе. Применение " +
                                   "не засчитано.");
                    return false;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} Получение: исключение логики товара «{goods.Name}», применение не засчитано: " +
                               exception);
                return false;
            }

            if (_isSessionReplaced)
                return false;

            _unsaved.AddApplied(goods.Guid, 1);
            RefreshAvailable();
            return true;
        }
    }
}
