using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Контроллер расчёта: вызов корня — синхронный или асинхронный, сброс статического состояния
    /// оркестратора на старте сессии и при снятии сбоя, снимок лимитов при подключении драйвера, очередь корней. Кадры
    /// корня считает <see cref="ImpactFrameController"/>. Единственный писатель состояния оркестратора, кроме вида чтения
    /// (его ставит область чтения — <see cref="CalculationScope"/>) и фазы идущего кадра (её ставит расчёт кадра); сброс
    /// всего состояния — здесь.
    /// </summary>
    /// <remarks>
    /// Контракт обращений шины к контроллеру:
    /// <list type="number">
    /// <item>Система не готова (драйвер не подключён или не инициализирован) или в сбое — каждая операция вызова
    /// синхронно, до постановки в очередь, пишет ошибку в лог и бросает <see cref="InvalidOperationException"/>
    /// вызывающему; в сбое исключение несёт причину сбоя вложенным. Так же отклоняется неверный вход: пустой источник,
    /// источник без капсулы, пустые цели (<see cref="ArgumentException"/>). Пропавшая цель (<c>null</c> в списке)
    /// допустима — её обрабатывает капсула.</item>
    /// <item>Асинхронный вызов не начинает расчёт до возврата: свободный оркестратор становится занятым и стартует
    /// разбор на следующем кадре приложения; занятый ставит корень в конец очереди без пропуска кадра. В оповещении о
    /// простое оркестратор свободен. Синхронный вызов считает только свою цепочку: корни, поставленные по ходу, стартуют
    /// на следующем кадре приложения. При занятом оркестраторе и из оповещения о простое он пишет ошибку в лог и отвечает
    /// «нет».</item>
    /// <item>Итог корня — лог со статусом либо исключение. Обработчик итога передают в вызов: он срабатывает до старта
    /// следующего корня очереди и до простоя. Исключение обработчика асинхронного корня — ошибка в лог, разбор
    /// продолжается; у синхронного оно уходит вызывающему, после простоя или отложенного старта.</item>
    /// <item>Отмена токеном — статус лога «отменён токеном», не исключение. Ожидающий корень снимается из очереди по
    /// отмене через контекст главного потока; без контекста — на месте (запуск только с главного потока). Идущий корень
    /// проверяет токен на старте и на границе кадров. У синхронного вызова токена нет.</item>
    /// <item>Исключение капсулы или реакции — доставка, не обработка: обработчику сбоя (асинхронный вызов) или вызывающему
    /// (синхронный вызов); от своего имени не логируется. Состояние не восстанавливается: система переходит в сбой —
    /// ожидающие корни завершаются исключением сбоя, новые вызовы до снятия сбоя или старта следующей сессии отклоняются
    /// громко; оба исключения несут причину вложенной. Исключение драйвера на уступке ведёт в сбой так же; перед
    /// отложенным стартом владельца у него нет — причину получают ожидающие корни.</item>
    /// <item>Состояние сбрасывается безусловно на старте сессии, до кода потребителя сцены; при подключении драйвера шина
    /// передаёт снимок лимитов. К драйверу контроллер обращается только через канал шины (срез, бюджет, уступка).</item>
    /// <item>Вход в сбой: после снятия ожидающих корней шина оповещает подписчиков о сбое — до возврата исключения
    /// владельцу корня; причина открыта на чтение.</item>
    /// <item>Снятие сбоя — только из сбоя и не во время входа в него — не из оповещения и не из обработчиков ожидавших
    /// корней (иначе ошибка в лог и «нет»): тот же сброс состояния, что на старте сессии,
    /// затем рассылка шины о снятии сбоя, последним — снятие занятости; корни, вызванные из рассылки, вместо этого
    /// разбираются со следующего кадра приложения. Цикл разбора к этому моменту уже завершён (вход в сбой его
    /// обрывает), поэтому сброс не попадает под идущий разбор.</item>
    /// <item>Драйвер подключается один раз за сессию (тип задан белым списком конфигурации драйверов); подключение
    /// состояние расчёта не трогает.</item>
    /// </list>
    /// </remarks>
    internal static partial class ImpactWaveController
    {
        /// <summary>Ключ владельца признака занятости; назначается один раз на домен.</summary>
        private static readonly object Key = new object();

        static ImpactWaveController() => ImpactWaveState.Busy.SetOwner(Key);

        /// <summary>
        /// Асинхронный вызов корня: итог получает один из двух обработчиков, оба обязательны. Обычный корень из открытой
        /// области превью — исключение: код, продолжающий превью, забыл указать вид, и настоящие значения изменились бы
        /// молча.
        /// </summary>
        internal static void RunQueued(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog, Action<Exception> onFailed, CancellationToken token,
            CalculationKind kind)
        {
            CheckReady();
            if (onFailed == null)
                throw Fail(new ArgumentNullException(nameof(onFailed)));
            if (kind == CalculationKind.Live && ImpactWaveState.IsPreviewRead)
                throw Fail(new InvalidOperationException(
                    "Root launch rejected: a live root cannot be placed from an open preview scope."));

            Launch(CreateRoot(source, targets, metadata, onLog, onFailed, token, kind));
        }

        /// <summary>
        /// Открывает область превью для кода вне кадра, пока оркестратор занят. Внутри кадра — исключение: область там
        /// задаёт вид корня. В сбое — тоже: расчёт сорван, в слотах не итог. При свободном оркестраторе — тоже:
        /// оповещения о занятости и простое не должны прийти подписчикам под открытой областью.
        /// </summary>
        internal static CalculationScope OpenPreview()
        {
            var refusal = ImpactWaveState.PreviewRefusal;
            if (refusal != null)
                throw Fail(new InvalidOperationException($"Preview scope rejected: {refusal}."));
            if (!ImpactWaveState.Busy.Value)
                throw Fail(new InvalidOperationException("Preview scope rejected: the orchestrator is not busy."));

            return new CalculationScope(CalculationKind.Preview);
        }

        /// <summary>
        /// Синхронный вызов корня — атомарное воздействие: его цепочка считается без уступок, лог приходит обработчику до
        /// простоя и до возврата. Занятый оркестратор или идущее оповещение о простое — ошибка в лог и «нет», обработчик не
        /// вызывается. Вид расчёта — всегда обычный.
        /// </summary>
        internal static bool RunImmediate(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog)
        {
            CheckReady();
            var root = CreateRoot(source, targets, metadata, onLog, null, default, CalculationKind.Live);
            if (ImpactWaveState.Busy.Value || ImpactWaveState.NotifyingIdle)
            {
                ImpactWaveTools.Error("Synchronous root call rejected: orchestrator is busy or notifying idle.");
                return false;
            }

            ProcessImmediate(root);
            return true;
        }

        /// <summary>
        /// Безусловный сброс статического состояния оркестратора на старте сессии, до кода потребителя сцены.
        /// </summary>
        /// <remarks>
        /// Ожидающие корни снимаются без выдачи. Признак занятости снимается последним. Лимиты не читаются — их читает
        /// подключение драйвера. Сам сброс идущий разбор не прерывает: разбор прошлой сессии к этому моменту уже
        /// остановлен — его ожидание кадра снимает UniTask при выходе из Play.
        /// </remarks>
        internal static void ResetSession()
        {
            ClearState();
            BecomeIdle();
        }

        /// <summary>
        /// Снятие сбоя: тот же сброс состояния, что на старте сессии, но только из сбоя; между сбросом и снятием
        /// занятости — рассылка о снятии сбоя, чтобы зависимые системы очистили своё до первого простоя. Корень,
        /// вызванный из рассылки, оставляет оркестратор занятым: разбор стартует на следующем кадре приложения.
        /// </summary>
        /// <param name="notifyFaultReset">Рассылка шины о снятии сбоя</param>
        /// <returns>Сбой снят; нет — системы нет в сбое (ошибка в лог)</returns>
        internal static bool ResetFault(Action notifyFaultReset)
        {
            if (ImpactWaveState.FaultCause == null)
            {
                ImpactWaveTools.Error("Fault reset rejected: ImpactWaveSystem is not faulted.");
                return false;
            }

            if (ImpactWaveState.EnteringFault)
            {
                ImpactWaveTools.Error("Fault reset rejected: the system is still entering the fault.");
                return false;
            }

            ClearState();
            notifyFaultReset();
            ContinueOrBecomeIdle();
            return true;
        }

        /// <summary>
        /// Сброс состояния оркестратора, кроме занятости: ожидающие корни снимаются без выдачи, причина сбоя
        /// стирается.
        /// </summary>
        private static void ClearState()
        {
            while (Dequeue() != null)
            {
            }

            ImpactWaveState.Phase = FramePhase.OutsideFrame;
            ImpactWaveState.ReadKind = CalculationKind.Live;
            ImpactWaveState.SliceStart = 0;
            ImpactWaveState.FaultCause = null;
            ImpactWaveState.NotifyingIdle = false;
            ImpactWaveState.EnteringFault = false;
        }

        /// <summary>Подключение драйвера: снимок лимитов, прочитанный шиной, и контекст главного потока.</summary>
        internal static void Connect(ImpactLimits limits)
        {
            ImpactWaveState.Limits = limits;
            _mainContext = SynchronizationContext.Current;
        }

        /// <summary>Система не готова — ошибка в лог и исключение вызывающему.</summary>
        private static void CheckReady()
        {
            if (!ImpactWaveBus.IsInit)
                throw Fail(new InvalidOperationException(
                    "ImpactWaveSystem is not ready: driver is not connected or not initialized."));
            if (ImpactWaveState.FaultCause != null)
                throw Fail(new InvalidOperationException(
                    "ImpactWaveSystem is faulted: a capsule or reaction exception stopped processing; " +
                    "root calls are refused until the fault is reset or the next session starts.",
                    ImpactWaveState.FaultCause));
        }

        /// <summary>Проверка входа и создание корня; цели копируются до проверки.</summary>
        private static ImpactRoot CreateRoot(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog, Action<Exception> onFailed, CancellationToken token,
            CalculationKind kind)
        {
            if (onLog == null)
                throw Fail(new ArgumentNullException(nameof(onLog)));
            if (kind != CalculationKind.Live && kind != CalculationKind.Preview)
                throw Fail(new ArgumentOutOfRangeException(nameof(kind), kind,
                    "Root launch rejected: unknown calculation kind."));

            var copy = ImpactFrameInput.CopyTargets(targets);
            var capsule = source?.Capsule;
            var issue = ImpactFrameInput.FindIssue(source, capsule, copy, out var parameter);
            if (issue != null)
                throw Fail(new ArgumentException($"Root launch rejected: {issue}.", parameter));

            return new ImpactRoot(source, capsule, copy, ImpactFrameInput.CollectParticipants(source, copy), metadata,
                onLog, onFailed, token, kind);
        }

        /// <summary>Ошибка в лог; возвращает исключение для броска.</summary>
        private static Exception Fail(Exception exception)
        {
            ImpactWaveTools.Error(exception.Message);
            return exception;
        }
    }
}
