using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Controllers;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.OnlineShopSystem.Bus
{
    /// <summary>
    /// Шина покупок за реальные деньги — единственная точка доступа игры и интерфейса к модулю: передаёт операции
    /// покупке и получению, отдаёт каталог, цены, права и доступное, рассылает события об их изменении.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Контроллеры привязывает самозапуск модуля. До привязки чтение пустое, а операция — исключение: вызывать её
    /// ещё рано.</item>
    /// <item>Ответы о правах и доступном достоверны только при <see cref="IsReady"/>. Отдельного события готовности нет:
    /// когда модуль готов, один раз приходят <see cref="OnRightsChanged"/> и <see cref="OnAvailableChanged"/>.</item>
    /// <item>Событие значит «перечитай состояние», а не «случилось новое». Кто включился позже события, читает состояние
    /// сам.</item>
    /// <item>События приходят раз в кадр, в его конце, и никогда — изнутри операции шины. Прочитать новое состояние можно
    /// и раньше события. Несколько изменений за кадр — одно событие. Порядок: цены, права, доступное, оплата.</item>
    /// <item>Из события можно вызвать любую операцию: она выполнится сразу, а её события придут в следующем
    /// кадре.</item>
    /// <item>Исключение подписчика — ошибка в лог; остальные подписчики событие получают.</item>
    /// <item>Пустой guid товара в вопросе и в операции — исключение.</item>
    /// <item>Главный поток. Статика сбрасывается при каждом входе в игру, и без перезагрузки домена тоже.</item>
    /// </list>
    /// </remarks>
    public static class OnlineShopBus
    {
        private const string LogTag = "[OnlineShop]";

        private static readonly IReadOnlyList<AvailableGoods> NothingAvailable = new AvailableGoods[0];

        private static IPurchaseController _purchases;
        private static IReceiveController _receiving;

        // Изменившееся с прошлой рассылки. Оплаты — по одной, в порядке первого изменения: в одном кадре могут
        // закончиться одна оплата и начаться другая, и итог первой не должен потеряться.
        private static readonly List<PaymentWaiting> ChangedPayments = new();
        private static bool _isPricesChanged;
        private static bool _isRightsChanged;
        private static bool _isAvailableChanged;

        /// <summary>
        /// Изменился набор купленного: платёж принят, право отозвано, хранилище вернулось к прежним данным. Приходит и
        /// тогда, когда запись на диск не удалась. Есть ли теперь товар у игрока, спрашивать у <see cref="IsOwned"/>:
        /// настройка товара сильнее оплаты
        /// </summary>
        public static event Action OnRightsChanged;

        /// <summary>
        /// Изменилось доступное к получению — в обе стороны: и после покупки, и после самого получения. Получать по одному
        /// применению на каждое такое событие — значит получить всё: своё получение поднимает его снова
        /// </summary>
        public static event Action OnAvailableChanged;

        /// <summary>
        /// Изменилась оплата: началась, сменился этап или номер повтора, закончилась. Промежуточный этап может отдельно не
        /// прийти, итог приходит всегда
        /// </summary>
        /// <remarks>
        /// Товар и итог брать из оплаты в самом событии: <see cref="LastPayment"/> и <see cref="State"/> к этому времени
        /// могут говорить уже о следующей. Переключатель ставить по <see cref="State"/>
        /// </remarks>
        public static event Action<PaymentWaiting> OnPaymentChanged;

        /// <summary>Получен новый список цен; заменены уже все</summary>
        public static event Action OnPricesChanged;

        /// <summary>
        /// Модуль готов: контроллеры привязаны, глобальное хранилище прочитано, каталог наполнен. Связь с площадкой сюда
        /// не входит: получить уже купленное можно и без неё
        /// </summary>
        public static bool IsReady => _receiving != null && GlobalSaveController.IsInit && Catalog.IsFilled;

        /// <summary>
        /// Все товары каталога, а не витрина: здесь есть и скрытые с неё, и закрытые настройкой, и настроенные с ошибкой. До
        /// загрузки каталога — пусто
        /// </summary>
        /// <remarks>
        /// Витрину показывает <c>GoodsShowcaseView</c>, состояние товара — <c>GoodsCardView</c>. Закрытый и настроенный с
        /// ошибкой снаружи не отличить: <see cref="Buy"/> по ним отвечает отказом
        /// </remarks>
        public static IReadOnlyList<OnlineGoods> Goods => Catalog.Items;

        /// <summary>
        /// Последняя начатая оплата, идущая или законченная; <c>null</c> — покупок в этом запуске не было. Пока у неё нет
        /// итога (<see cref="PaymentWaiting.Result"/>), купить ничего нельзя. Прервать её нельзя: она заканчивается ответом
        /// площадки или пределом времени и проверкой списка оплаченного
        /// </summary>
        public static PaymentWaiting LastPayment => _purchases?.LastPayment;

        /// <summary>
        /// Состояние для переключателя: чего ждёт идущая оплата или чем кончилась последняя.
        /// <see cref="OnlineShopState.Idle"/> — покупок в этом запуске не было, а не «можно купить»
        /// </summary>
        public static OnlineShopState State => LastPayment?.State ?? OnlineShopState.Idle;

        /// <summary>
        /// Доступное к получению: только товары, у которых есть хотя бы одно применение. Список не меняется, после
        /// изменения шина отдаёт новый. При <see cref="IsReady"/> список всегда посчитан
        /// </summary>
        public static IReadOnlyList<AvailableGoods> Available =>
            _receiving == null ? NothingAvailable : _receiving.Available;

        /// <summary>
        /// Каталог; наполняет узел загрузки модуля, последним из условий <see cref="IsReady"/>. Сразу после этого, не
        /// отдавая кадра, он проверяет готовность и запускает контроллеры: сначала получение, потом покупку. Не готово —
        /// ошибка в лог, запуска нет
        /// </summary>
        internal static GoodsCatalog Catalog { get; private set; } = new();

        /// <summary>Цены; заменяет покупка и сверка, когда площадка ответила</summary>
        internal static GoodsPrices Prices { get; private set; } = new();

        /// <summary>Товар каталога; <c>null</c> — такого нет или каталог ещё не загружен</summary>
        /// <param name="itemGuid">Guid товара</param>
        /// <exception cref="ArgumentException">Guid пуст</exception>
        public static OnlineGoods GetGoods(string itemGuid)
        {
            RequireGuid(itemGuid);
            return Catalog.Find(itemGuid);
        }

        /// <summary>Цена товара; <c>null</c> — цены нет, и купить товар нельзя</summary>
        /// <param name="itemGuid">Guid товара</param>
        /// <exception cref="ArgumentException">Guid пуст</exception>
        public static GoodsPrice GetPrice(string itemGuid)
        {
            RequireGuid(itemGuid);
            return Prices.Find(itemGuid);
        }

        /// <summary>
        /// Есть ли у игрока постоянный товар: открыт настройкой или оплачен. О расходнике не спрашивать: у него есть только
        /// доступное к получению
        /// </summary>
        /// <param name="itemGuid">Guid товара</param>
        /// <returns>
        /// <c>false</c> — товара нет: не оплачен или закрыт настройкой. Пока модуль не готов (<see cref="IsReady"/>) —
        /// всегда <c>false</c>, это значит «ещё неизвестно». Расходник и товар, которого нет в каталоге, — <c>false</c> и
        /// ошибка в лог
        /// </returns>
        /// <exception cref="ArgumentException">Guid пуст</exception>
        public static bool IsOwned(string itemGuid)
        {
            RequireGuid(itemGuid);
            return _receiving != null && _receiving.IsOwned(itemGuid);
        }

        /// <summary>
        /// Купить товар. Итог приходит в <see cref="OnPaymentChanged"/>. Идущая сверка покупке не мешает
        /// </summary>
        /// <param name="itemGuid">Guid товара</param>
        /// <returns>
        /// <c>false</c> — покупка не начата, событий не будет, причина — предупреждение в лог: модуль или площадка не
        /// готовы, прежняя оплата не закончена (<see cref="LastPayment"/>), товара нет в каталоге, он скрыт, без цены, уже
        /// есть у игрока, закрыт настройкой или настроен с ошибкой. <see cref="LastPayment"/> остаётся прежней
        /// </returns>
        /// <exception cref="ArgumentException">Guid пуст</exception>
        /// <exception cref="InvalidOperationException">Модуль ещё не запущен</exception>
        public static bool Buy(string itemGuid)
        {
            RequireGuid(itemGuid);
            return RequireBound(_purchases).Buy(itemGuid);
        }

        /// <summary>Сверить покупки с площадкой; если сверка уже идёт, вторая не начинается</summary>
        /// <returns>
        /// <c>true</c> — сверка идёт. Об её конце шина не сообщает: придут только события об изменившихся правах и
        /// доступном. <c>false</c> — модуль или площадка не готовы либо оплата не закончена (<see cref="LastPayment"/>);
        /// причина — предупреждение в лог
        /// </returns>
        /// <exception cref="InvalidOperationException">Модуль ещё не запущен</exception>
        public static bool RestorePurchases() => RequireBound(_purchases).RestorePurchases();

        /// <summary>
        /// Получить товары списка по порядку. Применения выдаются по одному, пока хватает места; отказ по одному товару
        /// остальным не мешает
        /// </summary>
        /// <param name="itemGuids">
        /// Guid товаров; пустой список — получать нечего, это не ошибка. Повторённый товар считается один раз, ошибка — в
        /// лог
        /// </param>
        /// <param name="amount">Сколько применений каждого товара списка</param>
        /// <returns>
        /// Сколько применений выдано по всем товарам вместе. Меньше запрошенного — причина в логе: модуль не готов, нет
        /// игровой сессии, вызвано изнутри выдачи или операции обычного магазина, товара нет в каталоге, он настроен с
        /// ошибкой, получать нечего, не хватило места, исключение логики выдачи
        /// </returns>
        /// <exception cref="ArgumentNullException">Списка нет</exception>
        /// <exception cref="ArgumentException">Guid в списке пуст; ничего не выдано</exception>
        /// <exception cref="ArgumentOutOfRangeException">Режим вне перечисления</exception>
        /// <exception cref="InvalidOperationException">Модуль ещё не запущен</exception>
        public static int Receive(IReadOnlyList<string> itemGuids, ReceiveAmount amount)
        {
            if (itemGuids == null)
                throw new ArgumentNullException(nameof(itemGuids), $"{LogTag} Нет списка товаров.");
            foreach (var itemGuid in itemGuids)
                RequireGuid(itemGuid);
            if (!Enum.IsDefined(typeof(ReceiveAmount), amount))
                throw new ArgumentOutOfRangeException(nameof(amount), amount, $"{LogTag} Неизвестный режим получения.");

            return RequireBound(_receiving).Receive(itemGuids, amount);
        }

        /// <summary>Получить всё: все доступные применения всех товаров</summary>
        /// <returns>
        /// Сколько применений выдано по всем товарам вместе. Осталось неполученное — причина в логе, те же, что у
        /// <see cref="Receive"/>
        /// </returns>
        /// <exception cref="InvalidOperationException">Модуль ещё не запущен</exception>
        public static int ReceiveAll() => RequireBound(_receiving).ReceiveAll();

        /// <summary>
        /// Привязать контроллеры — один раз за запуск, из самозапуска модуля. Привязываются и без провайдера площадки:
        /// купленное раньше можно получить и без него
        /// </summary>
        /// <param name="purchases">Покупка и сверка</param>
        /// <param name="receiving">Права и применения</param>
        /// <exception cref="ArgumentNullException">Контроллер не задан</exception>
        /// <exception cref="InvalidOperationException">Контроллеры уже привязаны</exception>
        internal static void Bind(IPurchaseController purchases, IReceiveController receiving)
        {
            if (purchases == null)
                throw new ArgumentNullException(nameof(purchases), $"{LogTag} Нет контроллера покупки.");
            if (receiving == null)
                throw new ArgumentNullException(nameof(receiving), $"{LogTag} Нет контроллера получения.");
            if (_purchases != null)
                throw new InvalidOperationException($"{LogTag} Контроллеры уже привязаны.");

            _purchases = purchases;
            _receiving = receiving;
        }

        /// <summary>
        /// Отметить для рассылки <see cref="OnRightsChanged"/>; вызывает только <see cref="IReceiveController"/>, когда
        /// набор платежей изменился в памяти и попытка записи сделана. Удалась ли запись на диск, не важно
        /// </summary>
        internal static void MarkRightsChanged()
        {
            _isRightsChanged = true;
            ScheduleSending();
        }

        /// <summary>
        /// Отметить для рассылки <see cref="OnAvailableChanged"/>; вызывает только <see cref="IReceiveController"/>, когда
        /// новый список уже отдаётся
        /// </summary>
        internal static void MarkAvailableChanged()
        {
            _isAvailableChanged = true;
            ScheduleSending();
        }

        /// <summary>Отметить для рассылки <see cref="OnPricesChanged"/>; вызывается после замены всех цен</summary>
        internal static void MarkPricesChanged()
        {
            _isPricesChanged = true;
            ScheduleSending();
        }

        /// <summary>
        /// Отметить для рассылки <see cref="OnPaymentChanged"/>; вызывается после записи изменения. Итог отмечается не
        /// раньше прав, которые дала эта оплата, иначе он придёт на кадр раньше них
        /// </summary>
        /// <param name="payment">Оплата, которая изменилась</param>
        /// <exception cref="ArgumentNullException">Оплаты нет</exception>
        internal static void MarkPaymentChanged(PaymentWaiting payment)
        {
            if (payment == null)
                throw new ArgumentNullException(nameof(payment), $"{LogTag} Нет изменившейся оплаты.");

            if (!ChangedPayments.Contains(payment))
                ChangedPayments.Add(payment);
            ScheduleSending();
        }

        private static void ScheduleSending() => TimeController.Accumulate(SendChanges, typeof(OnlineShopBus));

        // Отметки снимаются до рассылки: отмеченное подписчиком уходит в следующий кадр.
        private static void SendChanges()
        {
            var isPricesChanged = _isPricesChanged;
            var isRightsChanged = _isRightsChanged;
            var isAvailableChanged = _isAvailableChanged;
            var payments = ChangedPayments.ToArray();
            ClearChanges();

            if (isPricesChanged)
                Raise(OnPricesChanged, nameof(OnPricesChanged));
            if (isRightsChanged)
                Raise(OnRightsChanged, nameof(OnRightsChanged));
            if (isAvailableChanged)
                Raise(OnAvailableChanged, nameof(OnAvailableChanged));
            foreach (var payment in payments)
                RaisePaymentChanged(payment);
        }

        private static void ClearChanges()
        {
            _isPricesChanged = false;
            _isRightsChanged = false;
            _isAvailableChanged = false;
            ChangedPayments.Clear();
        }

        private static void RaisePaymentChanged(PaymentWaiting payment)
        {
            if (OnPaymentChanged == null)
                return;

            foreach (var subscriber in OnPaymentChanged.GetInvocationList())
            {
                try
                {
                    ((Action<PaymentWaiting>)subscriber).Invoke(payment);
                }
                catch (Exception exception)
                {
                    LogSubscriberFail(subscriber, nameof(OnPaymentChanged), exception);
                }
            }
        }

        private static void Raise(Action subscribers, string eventName)
        {
            if (subscribers == null)
                return;

            foreach (var subscriber in subscribers.GetInvocationList())
            {
                try
                {
                    ((Action)subscriber).Invoke();
                }
                catch (Exception exception)
                {
                    LogSubscriberFail(subscriber, eventName, exception);
                }
            }
        }

        private static void LogSubscriberFail(Delegate subscriber, string eventName, Exception exception) =>
            Debug.LogError($"{LogTag} Исключение подписчика {eventName} " +
                           $"{subscriber.Method.DeclaringType?.Name}.{subscriber.Method.Name}: {exception}");

        private static void RequireGuid(string itemGuid)
        {
            if (string.IsNullOrEmpty(itemGuid))
                throw new ArgumentException($"{LogTag} Guid товара пуст.", nameof(itemGuid));
        }

        private static T RequireBound<T>(T controller) where T : class =>
            controller ?? throw new InvalidOperationException(
                $"{LogTag} Модуль ещё не запущен: операция вызвана до привязки контроллеров.");

        // Сначала шина становится пустой, потом останавливаются прежние контроллеры. Рассылка снимается последней: очередь
        // кадра без перезагрузки домена не чистится, а отметить изменение могла и сама остановка.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            var purchases = _purchases;
            var receiving = _receiving;

            OnRightsChanged = null;
            OnAvailableChanged = null;
            OnPaymentChanged = null;
            OnPricesChanged = null;
            _purchases = null;
            _receiving = null;
            Catalog = new GoodsCatalog();
            Prices = new GoodsPrices();

            Stop(purchases);
            Stop(receiving);

            ClearChanges();
            TimeController.RemoveCall(typeof(OnlineShopBus));
        }

        private static void Stop(IDisposable controller)
        {
            try
            {
                controller?.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} Прежний контроллер не остановился: {exception}");
            }
        }
    }
}
