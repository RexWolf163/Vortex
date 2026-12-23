#if USING_VORTEX_SHOP
using System;
using Sirenix.OdinInspector;

namespace Vortex.Sdk.ShopSystem.Model.Logics
{
    /// <summary>
    /// Опциональная логика подтверждения намерения покупки — гейт ПЕРЕД оплатой. Полиморфна
    /// (задаётся через [SerializeReference] в пресете товара). В отличие от <see cref="PaymentLogic"/> и
    /// <see cref="DeliveryLogic"/> необязательна: <c>null</c> на товаре = подтверждение не требуется, покупка
    /// идёт сразу.
    ///
    /// Запускается ровно один раз на реальную покупку — в пути <c>Buy</c>, после <c>CanPay</c>/<c>CanDelivery</c>
    /// и до фиксации заказа. НЕ вызывается спекулятивно при формировании витрины (в отличие от <c>Can*</c>).
    ///
    /// Магазин согласия не ждёт: он передаёт запрос и заканчивает вызов, покупка при этом ещё не начата.
    /// Согласие — вызов переданного колбека: магазин заново проверяет возможность покупки и проводит её
    /// целиком. Отказ — колбек не вызван: покупка остаётся <see cref="PurchaseState.NotStarted"/>, в журнал
    /// не пишется, отменять нечего.
    /// </summary>
    [Serializable]
    public abstract class ConfirmationLogic
    {
        [DisplayAsString, ShowInInspector, HideLabel, PropertyOrder(-100)]
        private string Label => GetType().Name;

        /// <summary>
        /// Запросить подтверждение намерения покупки.
        /// </summary>
        /// <param name="guid">GUID товара.</param>
        /// <param name="count">Число запрошенных пачек.</param>
        /// <param name="onConfirmed">Согласие: провести покупку. Вызвать не больше одного раза, можно сразу,
        /// внутри запроса.</param>
        public abstract void Request(string guid, int count, Action onConfirmed);
    }
}
#endif
