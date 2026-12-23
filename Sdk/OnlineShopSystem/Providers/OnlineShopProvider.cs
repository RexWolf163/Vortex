using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Providers
{
    /// <summary>
    /// Контракт одной площадки: единственный путь, которым модуль запускает оплату, узнаёт оплаченное и цены и
    /// сообщает о записанном праве. Здесь же настройки, общие для всех площадок: таблица товаров, пределы ожидания и
    /// повторы.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Абстрактный класс, а не интерфейс: реализация выбирается в ассете настроек через <c>[SerializeReference]</c>.
    /// Правила для реализаций:
    /// </para>
    /// <list type="number">
    /// <item><c>[Serializable]</c> не наследуется — ставится на каждом классе. При переименовании или переносе класса
    /// нужен <c>[MovedFrom]</c>, иначе ассет потеряет провайдера.</item>
    /// <item>Класс компилируется всегда, под define площадки — только тело методов. Класс, которого в сборке нет, ассет
    /// теряет так же, как переименованный.</item>
    /// <item>Экземпляр живёт в ассете: рабочее состояние — не в сериализуемых полях.</item>
    /// <item>Каждый вызов отдаёт новую задачу, и завершается она в главном потоке Unity.</item>
    /// <item>Срок ожидания отсчитывает модуль и подаёт сигнал остановки. По сигналу операция заканчивается сразу;
    /// ответ, пришедший позже, модуль отбрасывает.</item>
    /// <item>Ожидаемый сбой (нет связи, отказ площадки) — возвращаемое значение. Исключение модуль считает ошибкой
    /// реализации: пишет её в лог, а ответа будто не было. <see cref="OperationCanceledException"/> после сигнала
    /// остановки ошибкой не считается.</item>
    /// <item>Платёж закрывается на площадке только в <see cref="ConfirmDeliveryAsync"/>: автоматическое завершение
    /// платежей в SDK площадки выключить.</item>
    /// <item>Одним платежом площадки не продаются товары разных видов. Все товары платежа есть и в таблице
    /// провайдера, и в каталоге: иначе платёж останется незакрытым, и площадка может вернуть деньги.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract partial class OnlineShopProvider
    {
        [SerializeField]
        [Tooltip("Товары этого издания и их id на площадке. Товара нет в таблице — в этом издании он не продаётся.")]
        private GoodsPlatformEntry[] goods = new GoodsPlatformEntry[0];

        [SerializeField, Min(10f)]
        [Tooltip("Сколько ждать результата оплаты, секунды реального времени. Игрок в это время вводит данные карты.")]
        private float waitLimit = 600f;

        [SerializeField, Min(1f)]
        [Tooltip("Сколько ждать ответа на остальные запросы (список оплаченного, цены, подтверждение), секунды реального " +
                 "времени.")]
        private float requestLimit = 30f;

        [SerializeField, Min(0)]
        [Tooltip("Сколько раз повторить запрос без нужного ответа: первый список оплаченного, цены, список, в котором ещё " +
                 "нет платежа, о котором площадка уже сообщила.")]
        private int retryCount = 5;

        [SerializeField, Min(0f)]
        [Tooltip("Пауза между повторами, секунды реального времени.")]
        private float retryPause = 3f;

        /// <summary>Сколько ждать результата оплаты, секунды реального времени</summary>
        internal float WaitLimit => waitLimit;

        /// <summary>Сколько ждать ответа на остальные запросы, секунды реального времени</summary>
        internal float RequestLimit => requestLimit;

        /// <summary>Сколько раз повторить запрос, на который нет нужного ответа</summary>
        internal int RetryCount => retryCount;

        /// <summary>Пауза между повторами, секунды реального времени</summary>
        internal float RetryPause => retryPause;

        /// <summary>
        /// Есть ли у товара свой id на площадке. Товар, которого площадка не знает, в список оплаченного попасть не мог, и
        /// по его отсутствию право не отзывается
        /// </summary>
        /// <param name="itemGuid">Guid товара</param>
        internal bool HasItem(string itemGuid) => FindPlatformId(itemGuid) != null;

        /// <summary>Написать в лог о товарах, чей id площадки занят другим товаром: они не продаются</summary>
        internal void LogTakenIds()
        {
            foreach (var entry in goods)
                if (!string.IsNullOrEmpty(entry.ItemGuid) && !string.IsNullOrEmpty(entry.PlatformId) && IsIdTaken(entry))
                    Debug.LogError($"[OnlineShop] Таблица провайдера: id «{entry.PlatformId}» товара «{entry.ItemGuid}» " +
                                   "уже стоит в строке выше у другого товара. Этот товар не продаётся.");
        }

        /// <summary>
        /// Товары, которые есть на площадке, — по одной строке на товар, guid и id заполнены. Те же, для которых
        /// <see cref="FindPlatformId"/> находит id
        /// </summary>
        protected IReadOnlyList<GoodsPlatformEntry> GetGoods()
        {
            var listed = new List<GoodsPlatformEntry>();
            foreach (var entry in goods)
                if (!string.IsNullOrEmpty(entry.ItemGuid) && FindEntry(entry.ItemGuid) == entry)
                    listed.Add(entry);
            return listed;
        }

        /// <summary>
        /// Id товара на площадке; <c>null</c> — в таблице его нет, id не заполнен или занят другим товаром: оплату по
        /// такому id получил бы не тот товар
        /// </summary>
        /// <param name="itemGuid">Guid товара</param>
        protected string FindPlatformId(string itemGuid) => FindEntry(itemGuid)?.PlatformId;

        private GoodsPlatformEntry FindEntry(string itemGuid)
        {
            var entry = FindFirst(itemGuid);
            return entry == null || string.IsNullOrEmpty(entry.PlatformId) || IsIdTaken(entry) ? null : entry;
        }

        // Продаётся товар только по первой своей строке
        private GoodsPlatformEntry FindFirst(string itemGuid) => Array.Find(goods, entry => entry.ItemGuid == itemGuid);

        /// <summary>
        /// Id товара стоит выше у другого: платежи по нему достаются тому. О лишней строке товара — <c>false</c>: по ней
        /// он не продаётся
        /// </summary>
        private bool IsIdTaken(GoodsPlatformEntry entry) =>
            FindFirst(entry.ItemGuid) == entry && FindItemGuid(entry.PlatformId) != entry.ItemGuid;

        /// <summary>
        /// Guid товара по id площадки; <c>null</c> — такого id в таблице нет, и платёж по нему отдаётся как
        /// <see cref="PaidRecord.Unrecognized"/>. Id из лишней строки товара тоже узнаётся, если по нему не продаётся
        /// другой: после смены id прежние платежи не теряются
        /// </summary>
        /// <param name="platformId">Id товара на площадке</param>
        /// <exception cref="ArgumentException">Id пуст</exception>
        protected string FindItemGuid(string platformId)
        {
            if (string.IsNullOrEmpty(platformId))
                throw new ArgumentException("Поиск товара: id площадки пуст.", nameof(platformId));

            string extra = null;
            foreach (var entry in goods)
            {
                if (entry.PlatformId != platformId || string.IsNullOrEmpty(entry.ItemGuid))
                    continue;

                if (FindFirst(entry.ItemGuid) == entry)
                    return entry.ItemGuid;
                extra ??= entry.ItemGuid;
            }

            return extra;
        }

        /// <summary>
        /// Площадка готова отвечать прямо сейчас. Не бросает. Готовность может пропасть сразу после ответа, поэтому
        /// остальные операции проверяют её сами
        /// </summary>
        public abstract bool IsReady { get; }

        /// <summary>
        /// Подключиться к площадке и дождаться готовности. Готовый провайдер заканчивает сразу, повторный вызов
        /// допустим. Конец ожидания готовности не обещает: модуль снова смотрит <see cref="IsReady"/>
        /// </summary>
        /// <param name="token">Остановка ожидания. Срока нет: модуль ждёт в фоне, пока приложение не закроется</param>
        public abstract UniTask WaitReadyAsync(CancellationToken token);

        /// <summary>
        /// Запустить оплату одной единицы товара и дождаться ответа площадки. Ответ решает, что увидит игрок; право на
        /// товар даёт только список оплаченного
        /// </summary>
        /// <remarks>
        /// <list type="number">
        /// <item>Вызывается внутри нажатия игрока: в вебе окно оплаты открывается только так, поэтому открыть его нужно
        /// до первого <c>await</c>.</item>
        /// <item>Расходник могут купить снова, пока прежний платёж ещё закрывается на площадке. Если она в этом случае
        /// отказывает, провайдер сначала дожидается своих незаконченных подтверждений этого товара.</item>
        /// </list>
        /// </remarks>
        /// <param name="itemGuid">Guid товара каталога</param>
        /// <param name="stopWaiting">
        /// Прекратить ожидание: вышел срок или закрывается приложение. Сам платёж не отменяется, ответ —
        /// <see cref="PaymentResult.NoResult"/> с id платежа, если он уже известен
        /// </param>
        /// <returns>
        /// Отказ — только если площадка точно не взяла деньги; товара нет в таблице провайдера — отказ с причиной
        /// <see cref="PaymentRefuseReason.ItemUnavailable"/>. Любое сомнение после запуска оплаты —
        /// <see cref="PaymentResult.NoResult"/>. Id платежа — тот же, что у записи этого товара в списке оплаченного,
        /// а не номер заказа
        /// </returns>
        public abstract UniTask<PaymentResult> PayAsync(string itemGuid, CancellationToken stopWaiting);

        /// <summary>
        /// Список всего оплаченного игроком в этой игре — не меньше чем по всем товарам таблицы провайдера. По нему
        /// модуль даёт и отзывает права: постоянный товар, которого в полученном списке нет, у игрока отзывается. Окон
        /// игроку не показывает
        /// </summary>
        /// <remarks>
        /// <list type="number">
        /// <item>Постоянный товар есть в каждом списке, пока площадка не вернула деньги, — и после
        /// <see cref="ConfirmDeliveryAsync"/> тоже. Расходник — до подтверждения, после него может исчезнуть.</item>
        /// <item>Только подлинные и завершённые платежи: отложенный попадает в список после оплаты, возвращённый — не
        /// попадает.</item>
        /// <item>Список получен этим запросом и полон. Площадка не готова, нет входа, известно, что связи нет, или часть
        /// данных не пришла — «ответа нет», даже если у площадки есть кэш. Кэш, который площадка отдала как обычный
        /// ответ, и список сервера игры — ответ; копия, сохранённая игрой, — не ответ.</item>
        /// <item>На каждую оплаченную единицу — своя запись со своим id. Он не меняется от запроса к запросу, переживает
        /// перезапуск игры и не достаётся другой покупке, в том числе следующей покупке того же расходника: с уже
        /// принятым id она не засчитается.</item>
        /// <item>В id нет управляющих и недопустимых в XML 1.0 символов: такой платёж модуль не примет и не подтвердит. Если
        /// у площадки они встречаются, провайдер кодирует id обратимо и одинаково во всех операциях.</item>
        /// <item>Площадка не даёт id платежа постоянного товара — провайдер строит его из неизменных данных площадки, а
        /// не из guid и своей таблицы. После возврата денег и новой покупки такой id может повториться.</item>
        /// <item>Площадка умеет перечислить покупки игры — запрашиваются все, а не только товары таблицы. Платёж за
        /// товар, которого в таблице нет, отдаётся через <see cref="PaidRecord.Unrecognized"/>, а не пропускается: если
        /// id товара на площадке в таблице сменили, право на прежнюю покупку держится только на этой записи.</item>
        /// </list>
        /// </remarks>
        /// <param name="token">Остановка ожидания; после неё — «ответа нет»</param>
        public abstract UniTask<ProviderAnswer<PaidRecord>> GetPaidAsync(CancellationToken token);

        /// <summary>
        /// Закрыть платёж на площадке: право на товар уже записано. Модуль вызывает операцию для каждой принятой записи,
        /// право по которой записано, и повторяет при каждой сверке, пока запись остаётся в списке, — в том числе после
        /// перезапуска игры. Новый неопознанный платёж и товар вне каталога не подтверждаются
        /// </summary>
        /// <remarks>
        /// <list type="number">
        /// <item>Повтор безвреден: «уже закрыт» и «закрывать нечего» — успех. Сбой провайдер пишет в лог сам:
        /// по концу операции модуль успех от сбоя не отличает.</item>
        /// <item><see cref="GoodsKind.Permanent"/> никогда не расходуется: израсходованный товар пропадёт из списка, и
        /// право на него отзовётся. Незнакомый вид — исключение.</item>
        /// <item>Платёж из нескольких единиц закрывается, когда подтверждены все его записи: закрытый раньше уносит с
        /// собой остальные.</item>
        /// <item>В платеже всё же оказались товары разных видов — он закрывается как постоянный, ничего не расходуя, и
        /// в лог пишется ошибка.</item>
        /// </list>
        /// </remarks>
        /// <param name="paymentId">Id записи из списка оплаченного (<see cref="PaidRecord.PaymentId"/>)</param>
        /// <param name="kind">Вид товара по каталогу</param>
        /// <param name="token">Остановка ожидания; подтверждение повторится при следующей сверке</param>
        public abstract UniTask ConfirmDeliveryAsync(string paymentId, GoodsKind kind, CancellationToken token);

        /// <summary>
        /// Цены товаров таблицы провайдера. Товар, у которого цены на площадке нет, в список не попадает, а провайдер
        /// пишет о нём в лог; список при этом остаётся ответом. Не удалось узнать цену хотя бы одного товара —
        /// «ответа нет»
        /// </summary>
        /// <param name="token">Остановка ожидания; после неё — «ответа нет»</param>
        public abstract UniTask<ProviderAnswer<GoodsPrice>> GetPricesAsync(CancellationToken token);
    }
}
