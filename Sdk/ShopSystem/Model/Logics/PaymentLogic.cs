#if USING_VORTEX_SHOP
using System;
using Sirenix.OdinInspector;

namespace Vortex.Sdk.ShopSystem.Model.Logics
{
    /// <summary>
    /// Абстрактная логика оплаты товара — сторона списания/возврата в сделке. Полиморфна (задаётся
    /// через [SerializeReference] в пресете товара). Обязательна для каждого товара; бесплатный товар —
    /// отдельная реализация с нулевой ценой.
    ///
    /// Логика синхронная: списание и возврат завершаются внутри вызова.
    /// </summary>
    [Serializable]
    public abstract class PaymentLogic
    {
        [DisplayAsString, ShowInInspector, HideLabel, PropertyOrder(-100)]
        private string Label => GetType().Name;

        /// <summary>
        /// Возвращает опорное численное значение
        /// </summary>
        /// <returns></returns>
        public abstract int GetCount();

        /// <summary>
        /// GUID предмета, к которому привязана логика (валюта оплаты). Доступен для чтения UI.
        /// null — логика не предметная (напр. бесплатно/лимит).
        /// </summary>
        public virtual string GetItemGuid() => null;

        /// <summary>
        /// Проверка возможности оплаты заданного кол-ва пакетов
        /// </summary>
        /// <param name="guid">GUID товара</param>
        /// <param name="count"></param>
        /// <returns></returns>
        public abstract bool CanPay(string guid, int count);

        /// <summary>
        /// Попытка оплаты по торговой операции. <c>false</c> — ничего не списано.
        /// </summary>
        /// <param name="operation"></param>
        /// <returns></returns>
        public abstract bool MakePay(ShopOperation operation);

        /// <summary>
        /// Попытка рефанда. Возврат false закрывает покупку как Failed («ни выдать, ни вернуть») — она уйдёт
        /// в GetStuck на ручной разбор.
        /// </summary>
        /// <param name="operation"></param>
        /// <returns></returns>
        public abstract bool MakeRefund(ShopOperation operation);
    }
}
#endif