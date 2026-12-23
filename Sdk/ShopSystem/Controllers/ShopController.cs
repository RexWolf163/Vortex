#if USING_VORTEX_SHOP
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.LoaderSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Core.System.ProcessInfo;
using Vortex.Sdk.ShopSystem.Bus;
using Vortex.Sdk.ShopSystem.Model;
using Vortex.Sdk.ShopSystem.Model.Logics;

namespace Vortex.Sdk.ShopSystem.Controllers
{
    /// <summary>
    /// Драйвер магазина (<see cref="IShopController"/> для <see cref="ShopBus"/>): стейт-машина покупки
    /// поверх каталога и логик оплаты/выдачи. Проводка синхронная — операция целиком проходит внутри вызова;
    /// вложенная операция (из подписчика событий магазина) отклоняется. Журнал/индексы ведёт через
    /// <see cref="ShopOperationsBus"/>.
    /// </summary>
    public class ShopController : Singleton<ShopController>, IShopController, IProcess
    {
        private ProcessData _processData = new()
        {
            Name = "Shop",
            Progress = 0,
            Size = 0
        };

        /// <summary>Саморегистрация драйвера в шину при старте приложения.</summary>
        [RuntimeInitializeOnLoadMethod]
        private static void Bootstrap()
        {
            if (!ShopBus.SetDriver(Instance))
            {
                return;
            }

            Loader.Register(Instance);
        }

        public async UniTask RunAsync(CancellationToken cancellationToken)
        {
            var items = Database.GetRecords<ShopItemModel>();
            foreach (var item in items)
                _shopItems.Add(item.GuidPreset, item);
            await UniTask.Yield();
            OnInit?.Invoke();
        }

        /// <summary>Драйвер инициализирован (каталог загружен). См. <see cref="Init"/>.</summary>
        public event Action OnInit;

        private Dictionary<string, ShopItemModel> _shopItems;

        // Идёт операция. Поднят только на время синхронного вызова: защищает покупку от операций, вызванных из
        // подписчиков её же событий (например, отмена на Paid дала бы и возврат, и выдачу).
        private bool _inOperation;

        /// <summary>
        /// Инициализация драйвера: наполнение каталога товарами из Database. Вызывается автоматически
        /// шиной при подключении драйвера. По завершении поднимает <see cref="OnInit"/>.
        /// </summary>
        public void Init()
        {
            //OnInit вызывается после завершения асинхронной загрузки данных
        }

        /// <summary>Отключение драйвера от шины. Незавершённых операций между вызовами нет — гасить нечего.</summary>
        public void Destroy()
        {
        }

        /// <summary>
        /// Покупка товара по guid. Отбивается изнутри другой операции и на неизвестном товаре (оба → null).
        /// Товар без обязательных логик закрывается как Failed без списания. Провал предпроверки → NotStarted.
        /// Без логики подтверждения покупка проводится сразу; с ней — отдаётся запрос, а покупка проводится
        /// по согласию, до него операция остаётся NotStarted.
        /// </summary>
        public ShopOperation Buy(string itemGuid, int count)
        {
            if (IsRejected("покупка"))
                return null;

            var item = GetItem(itemGuid);
            if (item == null) return null;

            if (IsMisconfigured(item))
                return FailMisconfigured(item, count);

            var operation = MakeNewOperation(item, count);
            if (item.ConfirmationLogic == null)
            {
                Run("покупка", () => Purchase(item, operation));
                return operation;
            }

            //Подтверждение — после платёжеспособности и места: незачем спрашивать о покупке, которая не пройдёт
            var allowed = false;
            Run("покупка", () => allowed = CanPurchase(item, operation));
            if (allowed)
                item.ConfirmationLogic.Request(item.GuidPreset, count,
                    () => Run("покупка", () => Purchase(item, operation)));

            return operation;
        }

        /// <summary>
        /// Прогон открытой покупки до терминала/равновесия. Точка входа восстановления после загрузки.
        /// </summary>
        public void Processing(ShopOperation operation)
        {
            var item = GetItem(operation.ItemGuid);
            if (item == null || IsMisconfigured(item))
            {
                //Товар пропал/сломан к моменту восстановления — не прогоняем (иначе NRE в логиках).
                //Покупку оставляем в текущем состоянии для ручного разбора.
                Debug.LogError($"[ShopController] Restore {operation.PurchaseGuid}: товар недоступен или без логик");
                return;
            }

            Run("доигрывание покупки", () => Advance(item, operation));
        }

        /// <summary>
        /// Подтверждение получения игроком покупки в состоянии Ready. Инициирует реальную выдачу
        /// (<see cref="MakeDeliveryForReady"/>, без правил AfterpayMode). При недоступной выдаче покупка
        /// остаётся Ready. Отбивается изнутри другой операции и при неверном состоянии.
        /// </summary>
        public void ConfirmDelivery(ShopOperation operation)
        {
            if (operation.State.Value != PurchaseState.Ready)
            {
                Debug.LogError("[ShopController] Wrong state of operation for ConfirmDelivery");
                return;
            }

            var item = GetItem(operation.ItemGuid);
            if (item == null) return;

            Run("подтверждение выдачи", () => MakeDeliveryForReady(item, operation));
        }

        /// <summary>
        /// Повтор выдачи для покупки в состоянии Pending (после сорванной автовыдачи). При успехе —
        /// Delivered, иначе — по политике. Отбивается изнутри другой операции и при неверном состоянии.
        /// </summary>
        public void RetryDelivery(ShopOperation operation)
        {
            if (operation.State.Value != PurchaseState.Pending)
            {
                Debug.LogError("[ShopController] Wrong state of operation for RetryDelivery");
                return;
            }

            var item = GetItem(operation.ItemGuid);
            if (item == null) return;

            Run("повтор выдачи", () => MakeDelivery(item, operation));
        }

        /// <summary>
        /// Отмена открытой покупки: оплата проведена (Paid/Ready/Pending) — возврат через
        /// <see cref="Refund"/> (при отказе возврата покупка закрывается как Failed); ещё не оплачено
        /// (Ordered) — закрытие как Cancelled; не начата или терминальна — ничего.
        /// </summary>
        public void CancelWithRefund(ShopOperation operation)
        {
            Run("отмена", () =>
            {
                switch (operation.State.Value)
                {
                    case PurchaseState.Paid:
                    case PurchaseState.Ready:
                    case PurchaseState.Pending:
                        var item = GetItem(operation.ItemGuid);
                        if (item != null)
                            Refund(item, operation);
                        break;
                    case PurchaseState.Ordered:
                        Commit(operation, PurchaseState.Cancelled);
                        break;
                    default:
                        // Delivered / Refunded / Cancelled / Failed / NotStarted — отменять нечего
                        break;
                }
            });
        }

        /// <summary>
        /// Совместная проверка списка логик — та же, что у набора (<see cref="BundleDelivery"/>). Состояние не
        /// меняет, поэтому изнутри другой операции не отбивается.
        /// </summary>
        public bool CanDeliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count) =>
            new BundleDelivery(logics).CanDelivery(itemGuid, count);

        /// <summary>
        /// Выдача списка логик вне покупки. Операция для логик создаётся здесь и наружу не уходит: в журнал не
        /// пишется, остаётся NotStarted. Отбивается изнутри другой операции.
        /// </summary>
        public bool Deliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count)
        {
            var bundle = new BundleDelivery(logics);
            var operation = new ShopOperation
            {
                PurchaseGuid = Crypto.GetNewGuid(),
                ItemGuid = itemGuid,
                BuyValue = bundle.GetCount(),
                RequestedCount = count
            };

            var delivered = false;
            Run("выдача вне покупки",
                () => delivered = bundle.CanDelivery(itemGuid, count) && bundle.MakeDelivery(operation));
            return delivered;
        }

        /// <summary>
        /// Приём словаря-каталога под заполнение. Шина отдаёт свой инстанс до вызова <see cref="Init"/>,
        /// который его наполняет из Database.
        /// </summary>
        public void SetIndex(Dictionary<string, ShopItemModel> shopItems)
        {
            _shopItems = shopItems;
        }

        /// <summary>
        /// Провести операцию. Исключение (логики или подписчика) останавливает её и пишется в лог: покупка
        /// остаётся в последнем состоянии, открытая — доигрывается при загрузке.
        /// </summary>
        private void Run(string action, Action step)
        {
            if (IsRejected(action))
                return;

            _inOperation = true;
            try
            {
                step();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _inOperation = false;
            }
        }

        /// <summary>Операция вызвана изнутри другой — отклоняется с предупреждением.</summary>
        private bool IsRejected(string action)
        {
            if (_inOperation)
                Debug.LogWarning($"[ShopController] Отклонено ({action}): идёт другая операция магазина");
            return _inOperation;
        }

        /// <summary>
        /// Предпроверка покупки: оплата, затем выдача. Состояние не меняет, в журнал не пишет.
        /// </summary>
        private static bool CanPurchase(ShopItemModel item, ShopOperation operation) =>
            item.PaymentLogic.CanPay(item.GuidPreset, operation.RequestedCount) &&
            item.DeliveryLogic.CanDelivery(item.GuidPreset, operation.RequestedCount);

        /// <summary>
        /// Полный цикл новой покупки: предпроверки (провал → остаётся NotStarted, без записи), фиксация
        /// заказа в журнал и прогон стейт-машины. Предпроверки идут и после подтверждения: пока окно было
        /// открыто, валюта и место могли измениться.
        /// </summary>
        private static void Purchase(ShopItemModel item, ShopOperation operation)
        {
            if (!CanPurchase(item, operation))
                return;

            Commit(operation, PurchaseState.Ordered);
            Advance(item, operation);
        }

        /// <summary>
        /// Продвижение покупки: Ordered → оплата, Paid/Pending → выдача. Каждый шаг — не больше одного раза.
        /// Ready не двигается: выдачу из него инициирует только явный <see cref="ConfirmDelivery"/>.
        /// </summary>
        private static void Advance(ShopItemModel item, ShopOperation operation)
        {
            if (operation.State.Value == PurchaseState.Ordered)
                MakePayment(item, operation);

            if (operation.State.Value is PurchaseState.Paid or PurchaseState.Pending)
                MakeDelivery(item, operation);
        }

        /// <summary>
        /// Оплата заказа (Ordered): успех → Paid, отказ логики → Cancelled (списания нет). Оба исхода
        /// фиксируются в журнал.
        /// </summary>
        private static void MakePayment(ShopItemModel item, ShopOperation operation) =>
            Commit(operation, item.PaymentLogic.MakePay(operation) ? PurchaseState.Paid : PurchaseState.Cancelled);

        /// <summary>
        /// Автоматическая выдача из Paid/Pending с применением политики <see cref="AfterpayMode"/>:
        /// под Ready-режимом свежий Paid уводится в Ready (без попытки выдачи); недоступная выдача и
        /// сорвавшаяся попытка обрабатываются одинаково — Pending / откат через <see cref="Refund"/>;
        /// при успехе — Delivered. Confirm-путь идёт отдельно (<see cref="MakeDeliveryForReady"/>) и сюда не
        /// заходит.
        /// </summary>
        private static void MakeDelivery(ShopItemModel item, ShopOperation operation)
        {
            var mode = ShopBus.Settings.AfterpayMode;
            var isPaid = operation.State.Value == PurchaseState.Paid;

            //AfterpayMode.Ready: автовыдачи нет — свежий Paid уводим в Ready, не пытаясь выдать.
            //Реальную выдачу инициирует игрок через ConfirmDelivery.
            if (isPaid && mode == AfterpayMode.Ready)
            {
                Commit(operation, PurchaseState.Ready);
                return;
            }

            if (TryDeliver(item, operation))
            {
                Commit(operation, PurchaseState.Delivered);
                return;
            }

            switch (mode)
            {
                case AfterpayMode.Pending:
                    if (isPaid)
                        Commit(operation, PurchaseState.Pending);
                    break;
                case AfterpayMode.Rollback:
                    Refund(item, operation);
                    break;
                case AfterpayMode.Ready:
                    //Сюда попадает только Pending при смене политики — состояние не трогаем.
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        /// <summary>
        /// Выдача по явному подтверждению игрока (из Ready) — без политики <see cref="AfterpayMode"/>:
        /// доступна выдача → Delivered, иначе покупка остаётся Ready (игрок повторит).
        /// </summary>
        private static void MakeDeliveryForReady(ShopItemModel item, ShopOperation operation)
        {
            if (TryDeliver(item, operation))
                Commit(operation, PurchaseState.Delivered);
        }

        /// <summary>Выдать, если выдача сейчас возможна.</summary>
        private static bool TryDeliver(ShopItemModel item, ShopOperation operation) =>
            item.DeliveryLogic.CanDelivery(item.GuidPreset, operation.RequestedCount) &&
            item.DeliveryLogic.MakeDelivery(operation);

        /// <summary>
        /// Возврат оплаты. <b>Всегда</b> терминализует покупку: успех → Refunded, отказ логики → Failed
        /// («ни выдать, ни вернуть» — покупка попадает в разбор через GetStuck). Вызывается из Rollback-ветки
        /// выдачи и из <see cref="CancelWithRefund"/>.
        /// </summary>
        private static void Refund(ShopItemModel item, ShopOperation operation) =>
            Commit(operation, item.PaymentLogic.MakeRefund(operation) ? PurchaseState.Refunded : PurchaseState.Failed);

        /// <summary>Переход состояния с фиксацией в журнале.</summary>
        private static void Commit(ShopOperation operation, PurchaseState state)
        {
            operation.SetState(state);
            ShopOperationsBus.MakeRecord(operation);
        }

        /// <summary>
        /// Заводит новую операцию (NotStarted) с новым PurchaseGuid и опорными значениями оплаты/выдачи
        /// из логик товара. Вызывается только для валидного товара (см. <see cref="IsMisconfigured"/>).
        /// </summary>
        private static ShopOperation MakeNewOperation(ShopItemModel item, int count)
        {
            var operation = new ShopOperation()
            {
                PurchaseGuid = Crypto.GetNewGuid(),
                ItemGuid = item.GuidPreset,
                BuyValue = item.DeliveryLogic.GetCount(),
                PayValue = item.PaymentLogic.GetCount(),
                RequestedCount = count
            };
            return operation;
        }

        /// <summary>
        /// Товар не может завершить сделку: нет логики оплаты (нечем платить/возвращать) или выдачи
        /// (DeliveryLogic == null — признак ошибки). Проверяется до списания.
        /// </summary>
        private static bool IsMisconfigured(ShopItemModel item) =>
            item.PaymentLogic == null || item.DeliveryLogic == null;

        /// <summary>
        /// Терминализация покупки по товару без обязательных логик: ни выдать, ни вернуть.
        /// Failed фиксируется в журнале (для GetStuck / техподдержки); списания не было, значения нулевые.
        /// </summary>
        private ShopOperation FailMisconfigured(ShopItemModel item, int count)
        {
            Debug.LogError(
                $"[ShopController] Item {item.GuidPreset} misconfigured (no pay/delivery logic) → Failed");

            var operation = new ShopOperation
            {
                PurchaseGuid = Crypto.GetNewGuid(),
                ItemGuid = item.GuidPreset,
                RequestedCount = count
            };
            Run("покупка", () => Commit(operation, PurchaseState.Failed));
            return operation;
        }

        /// <summary>Товар каталога по guid; неизвестный guid → лог ошибки и null.</summary>
        private ShopItemModel GetItem(string guid)
        {
            if (_shopItems.TryGetValue(guid, out var item)) return item;
            Debug.LogError($"[ShopController] Shop Item {guid} not found");
            return null;
        }

        public ProcessData GetProcessInfo() => _processData;

        public Type[] WaitingFor() => new[] { typeof(Database) };
    }
}
#endif
