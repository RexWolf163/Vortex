using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Очередь корней и разбор: постановка в очередь, асинхронный разбор с бюджетом и уступкой, синхронный разбор
    /// без уступок (синхронный вызов корня), выдача лога, снятие ожидающего корня по отмене.
    /// </summary>
    /// <remarks>
    /// Занятость поднята, пока корень считается, выдаёт лог или ждёт в очереди: у свободного оркестратора очередь пуста.
    /// Асинхронный вызов не начинает расчёт до возврата: со свободного оркестратора разбор стартует на следующем кадре
    /// приложения, у занятого корень ждёт своей очереди без пропуска кадра. Вызов из оповещения о простое — вызов со
    /// свободного оркестратора. Синхронный вызов считает без уступок только свой корень; асинхронный разбор уступает
    /// кадр по бюджету между кадрами и между корнями. Занятость снимается последним действием. Исключение капсулы или
    /// реакции не обрабатывается — доставляется владельцу корня, затем сбой. Сброс посреди сессии невозможен: состояние
    /// сбрасывается только на старте сессии и при снятии сбоя.
    /// </remarks>
    internal static partial class ImpactWaveController
    {
        /// <summary>Контекст главного потока, запомненный при подключении драйвера; через него снимаются отменённые ожидающие корни.</summary>
        private static SynchronizationContext _mainContext;

        private static readonly Action<object> QueuedCancelCallback = OnQueuedCancelled;
        private static readonly SendOrPostCallback RemoveCancelledCallback = RemoveCancelled;

        /// <summary>
        /// Постановка асинхронного корня: расчёт не начинается до возврата из вызова. Корень встаёт в конец очереди;
        /// если оркестратор был свободен, он становится занятым и разбор стартует на следующем кадре приложения. Занятый
        /// оркестратор разберёт корень в свою очередь, без пропуска кадра.
        /// </summary>
        /// <remarks>
        /// Корень встаёт в очередь до смены занятости: вызов из оповещения о занятости встанет за ним.
        /// </remarks>
        private static void Launch(ImpactRoot root)
        {
            var isFree = !ImpactWaveState.Busy.Value;
            Enqueue(root);
            if (!isFree)
                return;

            ImpactWaveState.Busy.Set(true, Key);
            StartDeferredAsync().Forget();
        }

        /// <summary>
        /// Отложенный старт разбора: пропуск кадра приложения, затем первый корень очереди. Все ожидающие отменены до
        /// старта — разбора нет, занятость снимается. Исключение драйвера на пропуске кадра — вход в сбой, как и посреди
        /// разбора: его причиной завершаются все ожидающие корни.
        /// </summary>
        private static async UniTaskVoid StartDeferredAsync()
        {
            try
            {
                await ImpactWaveBus.YieldFrame();
            }
            catch (Exception exception)
            {
                EnterFault(exception);
                return;
            }

            var first = Dequeue();
            if (first == null)
                BecomeIdle();
            else
                ProcessAsync(first).Forget();
        }

        /// <summary>Корень — в конец очереди; отмена токена снимает его из очереди.</summary>
        private static void Enqueue(ImpactRoot root)
        {
            root.QueueNode = ImpactWaveState.Queue.AddLast(root);
            if (root.Token.CanBeCanceled)
                root.CancelRegistration = root.Token.Register(QueuedCancelCallback, root, false);
        }

        /// <summary>Колбэк отмены (любой поток): только перенос снятия на главный поток.</summary>
        private static void OnQueuedCancelled(object root)
        {
            var context = _mainContext;
            if (context == null)
                RemoveCancelled(root);
            else
                context.Post(RemoveCancelledCallback, root);
        }

        /// <summary>Снять отменённый корень из очереди и выдать лог «отменён токеном».</summary>
        private static void RemoveCancelled(object state)
        {
            var root = (ImpactRoot)state;
            var node = root.QueueNode;
            if (node == null || node.List != ImpactWaveState.Queue)
                return;

            LeaveQueue(root);
            Deliver(root.OnLog,
                ImpactLogController.CreateRootLog(RootStatus.Cancelled, new List<ImpactFrameRecord>()));
        }

        /// <summary>
        /// Асинхронный разбор: корень и очередь до пустой; уступка по бюджету между кадрами и между корнями. Занятость уже
        /// поднята постановкой корня.
        /// </summary>
        /// <remarks>
        /// Исключение капсулы или реакции — доставка, не обработка: стека вызывающего у разбора нет, поэтому после входа в
        /// сбой его получает обработчик сбоя корня — единственный путь к владельцу.
        /// </remarks>
        private static async UniTaskVoid ProcessAsync(ImpactRoot first)
        {
            var root = first;
            try
            {
                ImpactWaveState.SliceStart = ImpactWaveBus.BeginSlice();

                var frames = new Stack<ImpactFrame>();
                while (true)
                {
                    frames.Clear();
                    var status = ImpactFrameController.StartRoot(root, frames);
                    while (status == RootStatus.None && frames.Count > 0)
                    {
                        status = ImpactFrameController.StepFrame(root, frames);
                        if (status != RootStatus.None || frames.Count == 0)
                            break;

                        await YieldIfExhausted();
                        if (root.Token.IsCancellationRequested)
                            status = RootStatus.Cancelled;
                    }

                    Deliver(root.OnLog, CreateLog(root, status));

                    var next = Dequeue();
                    if (next == null)
                    {
                        BecomeIdle();
                        return;
                    }

                    root = next;
                    await YieldIfExhausted();
                }
            }
            catch (Exception exception)
            {
                EnterFault(exception);
                Deliver(root.OnFailed, exception);
            }
        }

        /// <summary>
        /// Отдать итог корня обработчику вызвавшего. Исключение обработчика — в лог ошибок: разбор и остальные корни от
        /// него не зависят.
        /// </summary>
        private static void Deliver<T>(Action<T> handler, T outcome)
        {
            try
            {
                handler(outcome);
            }
            catch (Exception exception)
            {
                ImpactWaveTools.Error($"Root outcome handler failed: {exception}");
            }
        }

        /// <summary>Бюджет среза исчерпан — уступка до следующего кадра приложения и новый срез.</summary>
        private static async UniTask YieldIfExhausted()
        {
            if (!ImpactWaveBus.IsBudgetExhausted(ImpactWaveState.SliceStart))
                return;

            await ImpactWaveBus.YieldFrame();
            ImpactWaveState.SliceStart = ImpactWaveBus.BeginSlice();
        }

        /// <summary>
        /// Синхронный разбор: цепочка одного корня без уступок, затем его лог — обработчику вызвавшего, и только потом
        /// простой. Корни, поставленные по ходу или из обработчика, здесь не считаются: оркестратор остаётся занятым, их
        /// разбор стартует на следующем кадре приложения. Исключение обработчика уходит вызвавшему, когда оркестратор уже
        /// продолжил работу.
        /// </summary>
        private static void ProcessImmediate(ImpactRoot root)
        {
            ImpactWaveState.Busy.Set(true, Key);

            ImpactRootLog log;
            try
            {
                var frames = new Stack<ImpactFrame>();
                var status = ImpactFrameController.StartRoot(root, frames);
                while (status == RootStatus.None && frames.Count > 0)
                    status = ImpactFrameController.StepFrame(root, frames);
                log = CreateLog(root, status);
            }
            catch (Exception exception)
            {
                EnterFault(exception);
                throw;
            }

            try
            {
                root.OnLog(log);
            }
            finally
            {
                ContinueOrBecomeIdle();
            }
        }

        /// <summary>Дальше — вне разбора: есть ожидающие — отложенный старт, занятость остаётся; нет — простой.</summary>
        private static void ContinueOrBecomeIdle()
        {
            if (ImpactWaveState.Queue.Count > 0)
                StartDeferredAsync().Forget();
            else
                BecomeIdle();
        }

        /// <summary>
        /// Снять занятость при пустой очереди — единственный путь к простою. Асинхронный вызов из оповещения сразу
        /// поднимает занятость снова, его разбор стартует на следующем кадре приложения; синхронный вызов на время
        /// рассылки запрещён — его расчёт прошёл бы внутри неё.
        /// </summary>
        private static void BecomeIdle()
        {
            ImpactWaveState.NotifyingIdle = true;
            try
            {
                ImpactWaveState.Busy.Set(false, Key);
            }
            finally
            {
                ImpactWaveState.NotifyingIdle = false;
            }
        }

        /// <summary>Лог корня со статусом (без статуса — «завершён»).</summary>
        private static ImpactRootLog CreateLog(ImpactRoot root, RootStatus status) =>
            ImpactLogController.CreateRootLog(status == RootStatus.None ? RootStatus.Completed : status, root.Records);

        /// <summary>
        /// Вход в сбой — до доставки исключения владельцу корня: состояние разбора не восстанавливается; причина
        /// запоминается, ожидающие корни снимаются из очереди, их обработчики сбоя получают исключение с этой причиной,
        /// новые вызовы до снятия сбоя или старта следующей сессии отклоняются с ней же. Последним — оповещение шины о
        /// входе в сбой. Снятие сбоя отклоняется, пока вход не закончен: и из обработчиков ожидавших корней, и из
        /// оповещения.
        /// </summary>
        private static void EnterFault(Exception cause)
        {
            ImpactWaveState.EnteringFault = true;
            try
            {
                ImpactWaveState.FaultCause = cause;
                for (var waiting = Dequeue(); waiting != null; waiting = Dequeue())
                    Deliver(waiting.OnFailed, new InvalidOperationException(
                        "ImpactWaveSystem faulted before this root started.", cause));

                ImpactWaveBus.NotifyFaulted();
            }
            finally
            {
                ImpactWaveState.EnteringFault = false;
            }
        }

        /// <summary>Вынуть первый корень очереди; очередь пуста — <c>null</c>.</summary>
        private static ImpactRoot Dequeue()
        {
            var node = ImpactWaveState.Queue.First;
            if (node == null)
                return null;

            LeaveQueue(node.Value);
            return node.Value;
        }

        /// <summary>Корень покидает очередь: место освобождено, отмена токена его больше не снимает.</summary>
        private static void LeaveQueue(ImpactRoot root)
        {
            ImpactWaveState.Queue.Remove(root.QueueNode);
            root.QueueNode = null;
            root.CancelRegistration.Dispose();
        }
    }
}
