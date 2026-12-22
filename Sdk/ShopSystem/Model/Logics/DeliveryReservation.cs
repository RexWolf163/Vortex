#if USING_VORTEX_SHOP
using System;
using System.Collections.Generic;

namespace Vortex.Sdk.ShopSystem.Model.Logics
{
    /// <summary>
    /// Резерв совместной проверки выдачи: заявки логик, уже прошедших предпроверку в той же проверке.
    /// Набор (<see cref="BundleDelivery"/>) передаёт один резерв всем своим элементам, включая вложенные
    /// наборы, — так элементы, делящие один ресурс (место в инвентаре, лимит), проверяются вместе, а не
    /// каждый против нетронутого состояния.
    ///
    /// Магазин не знает, что такое ресурс и заявка: заявки хранятся по паре «ресурс + тип заявки», а
    /// толкует их логика, которая их пишет. Логика, ничего не делящая с другими, резерв не трогает.
    /// Резерв живёт одну проверку и ничего не бронирует на деле — состояние игры не меняется.
    /// </summary>
    public sealed class DeliveryReservation
    {
        private readonly Dictionary<(object Scope, Type Type), object> _claims = new();

        /// <summary>
        /// Заявки вида <typeparamref name="T"/> на ресурс <paramref name="scope"/>; при первом обращении
        /// создаются пустыми. Логика читает заявки предыдущих элементов и после успешной проверки
        /// дописывает свою.
        /// </summary>
        /// <param name="scope">Общий ресурс, на который заявляются элементы (например, инвентарь).</param>
        public T Claims<T>(object scope) where T : class, new()
        {
            var key = (scope, typeof(T));
            if (_claims.TryGetValue(key, out var claims))
                return (T)claims;

            var created = new T();
            _claims[key] = created;
            return created;
        }
    }
}
#endif
