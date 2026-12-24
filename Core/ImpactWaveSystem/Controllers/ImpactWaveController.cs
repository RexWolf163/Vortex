using System;
using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Контроллер расчёта: вызов корня — синхронный или асинхронный, очередь корней, переходы признака превью, сброс
    /// статического состояния оркестратора на старте сессии и при снятии сбоя, снимок лимитов при подключении драйвера.
    /// Кадры корня считает <see cref="ImpactFrameController"/>. Единственный писатель состояния оркестратора, кроме фазы
    /// идущего кадра и отметки «идёт шаг кадра» (их ставит расчёт кадра); сброс всего состояния — здесь.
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
    /// <item>Признак превью переключается только здесь. Недопустимый переход — ошибка в лог и исключение, состояние
    /// прежнее. Опускание удаляет текущий и ожидающие корни: их лог приходит со статусом «отменён» уже после опускания.
    /// Поднять признак из рассылок об опускании, «отменён» и о снятии сбоя нельзя: система остаётся вне превью, пока их
    /// не получили все.
    /// Разбор сверяет после каждой уступки, что его корень ещё текущий, и остаток удалённого бросает.</item>
    /// <item>Исключение капсулы или реакции — доставка, не обработка: обработчику сбоя (асинхронный вызов) или вызывающему
    /// (синхронный вызов); от своего имени не логируется. Состояние не восстанавливается: система переходит в сбой —
    /// ожидающие корни завершаются исключением сбоя, новые вызовы до снятия сбоя или старта следующей сессии отклоняются
    /// громко; оба исключения несут причину вложенной. Исключение драйвера на уступке ведёт в сбой так же; если текущего
    /// корня в этот момент нет, владельца у него нет.</item>
    /// <item>Состояние сбрасывается безусловно на старте сессии, до кода потребителя сцены; при подключении драйвера шина
    /// передаёт снимок лимитов. К драйверу контроллер обращается только через канал шины (срез, бюджет, уступка).</item>
    /// <item>Вход в сбой: после снятия ожидающих корней шина оповещает подписчиков о сбое — до возврата исключения
    /// владельцу корня; причина открыта на чтение.</item>
    /// <item>Снятие сбоя — только из сбоя и не во время входа в него — не из оповещения и не из обработчиков ожидавших
    /// корней (иначе ошибка в лог и «нет»): тот же сброс состояния, что на старте сессии, вместе с признаком превью и
    /// слотами; затем рассылка шины о снятии сбоя, затем оповещение о смене признака, если он был поднят, последним —
    /// снятие занятости; корни, вызванные из рассылок, вместо этого разбираются со следующего кадра приложения. Цикл
    /// разбора к этому моменту уже завершён (вход в сбой его обрывает), поэтому сброс не попадает под идущий разбор.</item>
    /// <item>Драйвер подключается один раз за сессию (тип задан белым списком конфигурации драйверов); подключение
    /// состояние расчёта не трогает.</item>
    /// </list>
    /// </remarks>
    internal static partial class ImpactWaveController
    {
        /// <summary>Ключ владельца признаков занятости и превью; один на домен.</summary>
        private static readonly object Key = new object();

        static ImpactWaveController()
        {
            ImpactWaveState.Busy.SetOwner(Key);
            ImpactWaveState.Preview.SetOwner(Key);
        }

        /// <summary>Асинхронный вызов корня: итог получает один из двух обработчиков, оба обязательны.</summary>
        internal static void RunQueued(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog, Action<Exception> onFailed)
        {
            CheckReady();
            if (onFailed == null)
                throw Fail(new ArgumentNullException(nameof(onFailed)));

            Launch(CreateRoot(source, targets, metadata, onLog, onFailed));
        }

        /// <summary>
        /// Синхронный вызов корня — атомарное воздействие: его цепочка считается без уступок, лог приходит обработчику до
        /// простоя и до возврата. Занятый оркестратор или идущее оповещение о простое — ошибка в лог и «нет», обработчик не
        /// вызывается.
        /// </summary>
        internal static bool RunImmediate(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog)
        {
            CheckReady();
            var root = CreateRoot(source, targets, metadata, onLog, null);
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
        /// Корни снимаются без выдачи. Признак превью создаётся заново: подписчики прошлой сессии отброшены, оповещения
        /// нет. Признак занятости снимается последним. Лимиты не читаются — их читает подключение драйвера. Сам сброс
        /// идущий разбор не прерывает: разбор прошлой сессии к этому моменту уже остановлен — его ожидание кадра снимает
        /// UniTask при выходе из Play.
        /// </remarks>
        internal static void ResetSession()
        {
            ClearState();
            ImpactWaveState.Preview = new PreviewFlag();
            ImpactWaveState.Preview.SetOwner(Key);
            ImpactWaveState.IsRaiseBlocked = false;
            BecomeIdle();
        }

        /// <summary>
        /// Снятие сбоя: тот же сброс состояния, что на старте сессии, но только из сбоя; между сбросом и снятием
        /// занятости — рассылка о снятии сбоя, чтобы зависимые системы очистили своё до первого простоя, и оповещение о
        /// смене признака превью. Корень, вызванный из рассылок, оставляет оркестратор занятым: разбор стартует на
        /// следующем кадре приложения.
        /// </summary>
        /// <remarks>
        /// Признак опускается вместе со сбросом, без оповещения: в рассылке о снятии сбоя система уже в обычном состоянии.
        /// Поднять его снова из обеих рассылок нельзя: подписчики признака узнают об опускании всегда. Запрет подъёма
        /// возвращается к прежнему, а не снимается: сбой мог случиться и быть снят внутри рассылки об опускании.
        /// Исключение подписчика признака уходит вызвавшему, простой наступает и в этом случае.
        /// </remarks>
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

            var wasPreview = ImpactWaveState.IsPreview;
            ClearState();
            ImpactWaveState.Preview.LowerSilently();
            var wasRaiseBlocked = ImpactWaveState.IsRaiseBlocked;
            ImpactWaveState.IsRaiseBlocked = true;
            try
            {
                notifyFaultReset();
                if (wasPreview)
                    ImpactWaveState.Preview.ForceUpdate();
            }
            finally
            {
                ImpactWaveState.IsRaiseBlocked = wasRaiseBlocked;
                ContinueOrBecomeIdle();
            }

            return true;
        }

        /// <summary>
        /// Сброс состояния оркестратора, кроме занятости, самого признака превью и запрета его подъёма: корни снимаются
        /// без выдачи, слоты превью — тоже, причина сбоя стирается.
        /// </summary>
        private static void ClearState()
        {
            ImpactWaveState.Queue.Clear();
            ImpactWaveState.CurrentRoot = null;
            ImpactPreviewSlotController.ReleaseAll();
            ImpactWaveState.Phase = FramePhase.OutsideFrame;
            ImpactWaveState.IsFrameStep = false;
            ImpactWaveState.SliceStart = 0;
            ImpactWaveState.FaultCause = null;
            ImpactWaveState.NotifyingIdle = false;
            ImpactWaveState.EnteringFault = false;
        }

        /// <summary>Подключение драйвера: снимок лимитов, прочитанный шиной.</summary>
        internal static void Connect(ImpactLimits limits) => ImpactWaveState.Limits = limits;

        /// <summary>Система не готова или в сбое — ошибка в лог и исключение вызывающему.</summary>
        private static void CheckReady()
        {
            if (!ImpactWaveBus.IsInit)
                throw Fail(new InvalidOperationException(
                    "ImpactWaveSystem is not ready: driver is not connected or not initialized."));
            CheckNotFaulted();
        }

        /// <summary>Система в сбое — ошибка в лог и исключение с причиной сбоя внутри.</summary>
        private static void CheckNotFaulted()
        {
            if (ImpactWaveState.FaultCause != null)
                throw Fail(new InvalidOperationException(
                    "ImpactWaveSystem is faulted: a capsule or reaction exception stopped processing; " +
                    "root calls and preview switching are refused until the fault is reset or the next session starts.",
                    ImpactWaveState.FaultCause));
        }

        /// <summary>Проверка входа и создание корня; цели копируются до проверки.</summary>
        private static ImpactRoot CreateRoot(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog, Action<Exception> onFailed)
        {
            if (onLog == null)
                throw Fail(new ArgumentNullException(nameof(onLog)));

            var copy = ImpactFrameInput.CopyTargets(targets);
            var capsule = source?.Capsule;
            var issue = ImpactFrameInput.FindIssue(source, capsule, copy, out var parameter);
            if (issue != null)
                throw Fail(new ArgumentException($"Root launch rejected: {issue}.", parameter));

            return new ImpactRoot(source, capsule, copy, ImpactFrameInput.CollectParticipants(source, copy), metadata,
                onLog, onFailed);
        }

        /// <summary>Ошибка в лог; возвращает исключение для броска.</summary>
        private static Exception Fail(Exception exception)
        {
            ImpactWaveTools.Error(exception.Message);
            return exception;
        }
    }
}
