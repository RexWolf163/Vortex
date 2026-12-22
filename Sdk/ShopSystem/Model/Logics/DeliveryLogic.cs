#if USING_VORTEX_SHOP
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;

namespace Vortex.Sdk.ShopSystem.Model.Logics
{
    /// <summary>
    /// Абстрактная логика выдачи товара — сторона получения в сделке. Полиморфна (задаётся через
    /// [SerializeReference] в пресете товара). Обязательна для каждого товара.
    /// </summary>
    [Serializable]
    public abstract class DeliveryLogic
    {
        [DisplayAsString, ShowInInspector, HideLabel, PropertyOrder(-100)]
        private string Label => GetType().Name;

        /// <summary>
        /// Возвращает опорное численное значение
        /// </summary>
        /// <returns></returns>
        public abstract int GetCount();

        /// <summary>
        /// GUID предмета, к которому привязана логика (выдаваемый товар). Доступен для чтения UI.
        /// null — логика не предметная.
        /// </summary>
        public virtual string GetItemGuid() => null;

        /// <summary>
        /// Проверка возможности получения заданного кол-ва пакетов
        /// </summary>
        /// <param name="guid">GUID товара</param>
        /// <param name="count"></param>
        /// <param name="ct">Токен отмены. Отмена прерывает проверку.</param>
        /// <returns></returns>
        public abstract UniTask<bool> CanDelivery(string guid, int count, CancellationToken ct);

        /// <summary>
        /// Проверка в составе совместной проверки (набора): <paramref name="reservation"/> несёт заявки
        /// логик, уже проверенных до этой. Логика, делящая ресурс с другими (место в инвентаре, лимит),
        /// переопределяет метод: проверяет себя вместе с заявками и при успехе дописывает свою. По
        /// умолчанию — обычная <see cref="CanDelivery(string,int,CancellationToken)"/>: логика ни с кем
        /// ресурс не делит.
        /// </summary>
        /// <param name="guid">GUID товара</param>
        /// <param name="count">Число запрошенных пачек</param>
        /// <param name="reservation">Резерв совместной проверки; не null.</param>
        /// <param name="ct">Токен отмены. Отмена прерывает проверку.</param>
        public virtual UniTask<bool> CanDelivery(string guid, int count, DeliveryReservation reservation,
            CancellationToken ct) => CanDelivery(guid, count, ct);

        /// <summary>
        /// Попытка получения по указанной операции.
        /// При отмене должна пробросить <see cref="OperationCanceledException"/>.
        /// </summary>
        /// <param name="operation"></param>
        /// <param name="ct">Токен отмены идущего процесса.</param>
        /// <returns></returns>
        public abstract UniTask<bool> MakeDelivery(ShopOperation operation, CancellationToken ct);
    }
}
#endif