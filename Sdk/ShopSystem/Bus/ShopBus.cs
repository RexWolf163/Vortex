#if USING_VORTEX_SHOP
using System;
using Vortex.Core.Extensions.LogicExtensions.Actions;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.ShopSystem.Model;
using Vortex.Sdk.ShopSystem.Model.Logics;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Sdk.ShopSystem.Presets;

namespace Vortex.Sdk.ShopSystem.Bus
{
    /// <summary>
    /// Публичная шина магазина (проводка) — фасад над драйвером <see cref="IShopController"/>: покупка,
    /// подтверждение/повтор выдачи, отмена, выдача вне покупки, доступ к каталогу и настройкам. Учёт (журнал, история,
    /// свёртки покупок) — в <see cref="ShopOperationsBus"/>.
    /// </summary>
    public class ShopBus : SystemController<ShopBus, IShopController>
    {
        /// <summary>Шлюз готовности: подписки выполнятся после подключения драйвера и загрузки настроек.</summary>
        public static InitValve OnReady { get; } = InitValve.Create(out OnInitComplete);

        private static readonly Action OnInitComplete;
        private readonly Dictionary<string, ShopItemModel> _shopItems = new();

        /// <summary>Каталог товаров, доступный только для чтения.</summary>
        public IReadOnlyDictionary<string, ShopItemModel> ShopItems => _shopItems;

        private ShopSettings _settings;

        /// <summary>Настройки магазина (политика AfterpayMode). Внутренний доступ для драйвера.</summary>
        internal static ShopSettings Settings => Instance._settings;

        /// <summary>Подключение драйвера: отдаём ему каталог под заполнение, грузим настройки, открываем шлюз.</summary>
        protected override void OnDriverConnect()
        {
            Driver.SetIndex(_shopItems);

            _settings = Resources.LoadAll<ShopSettings>("")[0];

            Debug.Log($"[ShopBus] Init");
            OnInit += OnInitComplete;
        }

        /// <summary>Отключение драйвера: очистка каталога.</summary>
        protected override void OnDriverDisconnect()
        {
            _shopItems.Clear();
        }

        /// <summary>Покупка товара по его guid. См. <see cref="IShopController.Buy"/>.</summary>
        public static ShopOperation Buy(string itemGuid, int count) => Driver.Buy(itemGuid, count);

        /// <summary>Доигрывание открытой покупки (используется восстановлением после загрузки).</summary>
        public static void RestoreOperation(ShopOperation operation) => Driver.Processing(operation);

        /// <summary>Подтверждение получения покупки в состоянии Ready.</summary>
        public static void ConfirmDelivery(ShopOperation operation) => Driver.ConfirmDelivery(operation);

        /// <summary>Повтор выдачи покупки в состоянии Pending.</summary>
        public static void RetryDelivery(ShopOperation operation) => Driver.RetryDelivery(operation);

        /// <summary>Отмена открытой покупки: возвращает оплату, если она была проведена.</summary>
        public static void CancelWithRefund(ShopOperation operation) => Driver.CancelWithRefund(operation);

        /// <summary>Хватит ли места выдать весь список логик. См. <see cref="IShopController.CanDeliver"/>.</summary>
        public static bool CanDeliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count) =>
            Driver.CanDeliver(itemGuid, logics, count);

        /// <summary>Выдать список логик вне покупки. См. <see cref="IShopController.Deliver"/>.</summary>
        public static bool Deliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count) =>
            Driver.Deliver(itemGuid, logics, count);
    }
}
#endif