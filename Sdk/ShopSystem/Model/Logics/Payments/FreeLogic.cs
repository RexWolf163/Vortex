#if USING_VORTEX_SHOP
using System;

namespace Vortex.Sdk.ShopSystem.Model.Logics.Payments
{
    /// <summary>
    /// Оплата с нулевой ценой: товар отдаётся без списания, возврат всегда успешен. Каноничный способ
    /// собрать бесплатный товар — именно отдельной логикой, а не null-ссылкой: пустая логика делает
    /// товар нефункциональным (покупка уходит в Failed).
    /// </summary>
    [Serializable]
    public class FreeLogic : PaymentLogic
    {
        public override int GetCount() => 1;

        public override bool CanPay(string guid, int count) => true;

        public override bool MakePay(ShopOperation operation) => true;

        public override bool MakeRefund(ShopOperation operation) => true;
    }
}
#endif