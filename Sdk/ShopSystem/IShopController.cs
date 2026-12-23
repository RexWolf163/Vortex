#if USING_VORTEX_SHOP
using System.Collections.Generic;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.ShopSystem.Model;
using Vortex.Sdk.ShopSystem.Model.Logics;

namespace Vortex.Sdk.ShopSystem
{
    /// <summary>
    /// Драйвер проводки. Все операции синхронные: к возврату из вызова покупка уже в терминале или
    /// равновесии. Операция, вызванная изнутри другой (из подписчика событий магазина), отклоняется.
    /// </summary>
    public interface IShopController : ISystemDriver
    {
        /// <summary>
        /// Покупка. Возвращает модель операции; <c>null</c> — товар неизвестен или идёт другая операция.
        /// У товара с логикой подтверждения возвращается <see cref="PurchaseState.NotStarted"/>: покупка
        /// пройдёт по согласию, итог придёт в состояние этой же модели.
        /// </summary>
        public ShopOperation Buy(string itemGuid, int count);

        /// <summary>
        /// Подтверждение получения из Ready
        /// </summary>
        public void ConfirmDelivery(ShopOperation operation);

        /// <summary>
        /// Повтор выдачи из Pending
        /// </summary>
        public void RetryDelivery(ShopOperation operation);

        /// <summary>
        /// Прогон открытой покупки до терминала/равновесия. Точка входа восстановления после загрузки.
        /// </summary>
        public void Processing(ShopOperation operation);

        /// <summary>
        /// Отмена открытой покупки: возвращает оплату, если она была проведена.
        /// </summary>
        public void CancelWithRefund(ShopOperation operation);

        /// <summary>
        /// Можно ли сейчас выдать весь список логик вместе (хватит ли места). Проверка совместная, как у набора
        /// (<see cref="BundleDelivery"/>): отказ одной логики — отказ всему списку. Ничего не меняет.
        /// </summary>
        /// <param name="itemGuid">GUID того, за что выдаётся; в каталоге магазина его может не быть</param>
        /// <param name="logics">Логики выдачи. Пустой список или пустой элемент — ошибка в лог и <c>false</c></param>
        /// <param name="count">Число пачек</param>
        public bool CanDeliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count);

        /// <summary>
        /// Выдать список логик вне покупки: оплаты нет, в журнал магазина ничего не пишется. Перед выдачей —
        /// <see cref="CanDeliver"/>: не хватает места хоть одной логике — не выдаётся ничего.
        /// <c>true</c> — выдано всё. <c>false</c> — не хватило места, вызвано изнутри операции магазина или логика
        /// отказала посреди выдачи (ошибка в лог). В последнем случае выданное раньше остаётся у игрока, и повторный
        /// вызов выдаст его ещё раз: отката у логик нет.
        /// </summary>
        /// <inheritdoc cref="CanDeliver"/>
        public bool Deliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count);

        /// <summary>
        /// Передача индекса под заполнение
        /// </summary>
        /// <param name="shopItems"></param>
        void SetIndex(Dictionary<string, ShopItemModel> shopItems);
    }
}
#endif
