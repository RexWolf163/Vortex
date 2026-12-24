using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Очередь корней и разбор: постановка в очередь, асинхронный разбор с бюджетом и уступкой, синхронный разбор
    /// без уступок (синхронный вызов корня), выдача лога, вход в сбой и переход в простой.
    /// </summary>
    /// <remarks>
    /// Занятость поднята, пока корень считается, выдаёт лог или ждёт в очереди: у свободного оркестратора корней нет.
    /// Асинхронный вызов не начинает расчёт до возврата: со свободного оркестратора разбор стартует на следующем кадре
    /// приложения, у занятого корень ждёт своей очереди без пропуска кадра. Вызов из оповещения о простое — вызов со
    /// свободного оркестратора. Синхронный вызов считает без уступок только свой корень; асинхронный разбор уступает
    /// кадр по бюджету между кадрами и между корнями. Занятость снимается последним действием. Исключение капсулы или
    /// реакции не обрабатывается — доставляется владельцу корня, затем сбой. Корни посреди разбора удаляет только
    /// опускание признака превью; сброс состояния посреди сессии бывает только при снятии сбоя.
    /// </remarks>
    internal static partial class ImpactWaveController
    {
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
            ImpactWaveState.Queue.Enqueue(root);
            if (!isFree)
                return;

            ImpactWaveState.Busy.Set(true, Key);
            StartDeferredAsync().Forget();
        }

        /// <summary>
        /// Отложенный старт разбора: пропуск кадра приложения, затем разбор очереди. Все ожидающие удалены до старта —
        /// разбора нет, занятость снимается. Исключение драйвера на пропуске кадра — вход в сбой, как и посреди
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

            if (ImpactWaveState.Queue.Count == 0)
                BecomeIdle();
            else
                ProcessAsync().Forget();
        }

        /// <summary>
        /// Асинхронный разбор: очередь до пустой; уступка по бюджету между кадрами и между корнями. Занятость уже
        /// поднята постановкой корня.
        /// </summary>
        /// <remarks>
        /// За время уступки опускание признака превью могло удалить корень: он больше не текущий, лог ему уже выдан —
        /// остаток бросается, берётся следующий корень очереди.
        /// <para>Исключение капсулы или реакции — доставка, не обработка: стека вызывающего у разбора нет, поэтому после
        /// входа в сбой его получает обработчик сбоя корня — единственный путь к владельцу.</para>
        /// </remarks>
        private static async UniTaskVoid ProcessAsync()
        {
            try
            {
                var frames = new Stack<ImpactFrame>();
                var root = TakeNext();
                ImpactWaveState.SliceStart = ImpactWaveBus.BeginSlice();
                while (root != null)
                {
                    frames.Clear();
                    ImpactFrameController.StartRoot(root, frames);
                    var status = RootStatus.None;
                    while (IsCurrent(root))
                    {
                        status = ImpactFrameController.StepFrame(root, frames);
                        if (IsChainDone(status, frames))
                            break;
                        await YieldIfExhausted();
                    }

                    if (IsCurrent(root))
                        Deliver(root.OnLog, Complete(root, status));

                    root = TakeNext();
                    if (root != null)
                        await YieldIfExhausted();
                }

                BecomeIdle();
            }
            catch (Exception exception)
            {
                var owner = ImpactWaveState.CurrentRoot;
                EnterFault(exception);
                if (owner != null)
                    Deliver(owner.OnFailed, exception);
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
        /// <remarks>
        /// Корень становится текущим до оповещения о занятости: поднять превью из этого оповещения уже нельзя, а
        /// опустить можно — тогда корень удалён и лог «отменён» ему уже выдан.
        /// </remarks>
        private static void ProcessImmediate(ImpactRoot root)
        {
            ImpactWaveState.CurrentRoot = root;
            ImpactWaveState.Busy.Set(true, Key);
            if (!IsCurrent(root))
            {
                ContinueOrBecomeIdle();
                return;
            }

            ImpactRootLog log;
            try
            {
                var frames = new Stack<ImpactFrame>();
                ImpactFrameController.StartRoot(root, frames);
                RootStatus status;
                do
                    status = ImpactFrameController.StepFrame(root, frames);
                while (!IsChainDone(status, frames));
                log = Complete(root, status);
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

        /// <summary>Вынуть первый корень очереди и сделать текущим; очередь пуста — <c>null</c>.</summary>
        private static ImpactRoot TakeNext()
        {
            ImpactWaveState.CurrentRoot = ImpactWaveState.Queue.Count > 0 ? ImpactWaveState.Queue.Dequeue() : null;
            return ImpactWaveState.CurrentRoot;
        }

        /// <summary>После шага кадра цепочка закончена: корень прерван или кадров в стеке больше нет.</summary>
        private static bool IsChainDone(RootStatus status, Stack<ImpactFrame> frames) =>
            status != RootStatus.None || frames.Count == 0;

        /// <summary>Корень ещё текущий — его не удалило опускание признака превью.</summary>
        private static bool IsCurrent(ImpactRoot root) => ReferenceEquals(ImpactWaveState.CurrentRoot, root);

        /// <summary>
        /// Корень посчитан: перестаёт быть текущим до выдачи итога, поэтому его обработчик вправе переключить признак
        /// превью. Возвращает лог для выдачи.
        /// </summary>
        private static ImpactRootLog Complete(ImpactRoot root, RootStatus status)
        {
            ImpactWaveState.CurrentRoot = null;
            return CreateLog(root, status == RootStatus.None ? RootStatus.Completed : status);
        }

        /// <summary>Лог корня с итоговым статусом: снимок кадров, закрытых к этому моменту.</summary>
        private static ImpactRootLog CreateLog(ImpactRoot root, RootStatus status) =>
            ImpactLogController.CreateRootLog(status, root.Records);

        /// <summary>
        /// Вход в сбой — до доставки исключения владельцу корня: состояние разбора не восстанавливается; причина
        /// запоминается, ожидающие корни снимаются из очереди, их обработчики сбоя получают исключение с этой причиной,
        /// новые вызовы до снятия сбоя или старта следующей сессии отклоняются с ней же. Последним — оповещение шины о
        /// входе в сбой. Снятие сбоя отклоняется, пока вход не закончен: и из обработчиков ожидавших корней, и из
        /// оповещения. Признак превью остаётся таким, каким был.
        /// </summary>
        private static void EnterFault(Exception cause)
        {
            ImpactWaveState.EnteringFault = true;
            try
            {
                ImpactWaveState.FaultCause = cause;
                ImpactWaveState.CurrentRoot = null;
                while (ImpactWaveState.Queue.Count > 0)
                    Deliver(ImpactWaveState.Queue.Dequeue().OnFailed, new InvalidOperationException(
                        "ImpactWaveSystem faulted before this root started.", cause));

                ImpactWaveBus.NotifyFaulted();
            }
            finally
            {
                ImpactWaveState.EnteringFault = false;
            }
        }
    }
}
