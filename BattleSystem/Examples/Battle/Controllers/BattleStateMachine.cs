using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.LoaderSystem.Bus;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Машина состояний боя — единственный вызывающий сеттеров этапа, победителя, причины и процесса: сверка перехода с
    /// таблицей состояний, запись перехода (этап последним), регистрация и снятие ростера основы и его перестройка на
    /// выходе из «загрузки» (изгнанные уходят из доступных), пуск и остановка
    /// сторожа, оповещение после записи, запуск процесса после оповещения.
    /// </summary>
    /// <remarks>
    /// Порядок перехода: подготовка с чужим кодом (сборка снимка) → повторная сверка этапа и процесса (сменились —
    /// тихо прекратить) → запись только своими сеттерами → оповещение → чужой код после оповещения (запуск процесса,
    /// снятие сбоя ImpactWave). Между сверкой и оповещением чужого кода нет; исключение — выключение: оно начинается с
    /// опускания признака превью, о котором ImpactWave оповещает своих подписчиков.
    /// Переход вне таблицы — ошибка в лог, состояние не меняется. Шаг боя выполняется целиком: сигналы, пришедшие во
    /// время шага или рассылки событий боя (выход игры в «выключено», «Отказ», применение снимка, простой), ждут их
    /// конца в одной очереди и разбираются на выходе самого внешнего шага, каждый своим шагом, — подписчики видят
    /// переходы по порядку. Первое исключение подписчика смены этапа — «Отказ» после
    /// рассылки; в рассылке о входе в «отказ» и «выключен» — только лог.
    /// </remarks>
    internal static class BattleStateMachine
    {
        private static readonly List<Action> Signals = new();

        private static bool _rosterRegistered;

        /// <summary>
        /// Бой выключился посреди расчёта, и расчёт ещё идёт. Ставит выход в «выключен», снимают простой и сбой ImpactWave
        /// </summary>
        private static bool _isWaveTail;

        private static CancellationTokenSource _releaseRetry;

        private static int _stepDepth;

        private static BattleData Data => BattleController.Data;

        /// <summary>
        /// Идёт шаг боя: операция, обработка чужого события, отрезок процесса или сигнал из очереди. Чужой код,
        /// вызванный боем внутри шага, операций боя не выполняет (кроме заявок), его сигналы ждут конца шага
        /// </summary>
        internal static bool InStep => _stepDepth > 0;

        /// <summary>
        /// Выполнить тело шагом боя; на выходе самого внешнего шага, в том числе по исключению, — разобрать отложенные
        /// сигналы, каждый своим шагом
        /// </summary>
        /// <param name="body">Тело шага</param>
        internal static void Step(Action body)
        {
            _stepDepth++;
            try
            {
                body();
            }
            finally
            {
                _stepDepth--;
                DrainSignals();
            }
        }

        /// <summary>
        /// Выполнить тело шагом боя и вернуть его ответ; ответ считается до разбора отложенных сигналов
        /// </summary>
        /// <param name="body">Тело шага</param>
        internal static T Step<T>(Func<T> body)
        {
            _stepDepth++;
            try
            {
                return body();
            }
            finally
            {
                _stepDepth--;
                DrainSignals();
            }
        }

        /// <summary>
        /// Сигнал в бой: всегда в общую очередь; вне шага и рассылки событий боя очередь сразу разбирается по порядку
        /// (сигнал не обгоняет уже стоящие), каждый сигнал — своим шагом. Исключение сигнала — «Отказ»
        /// </summary>
        /// <param name="signal">Сигнал</param>
        internal static void Signal(Action signal)
        {
            Signals.Add(signal);
            DrainSignals();
        }

        /// <summary>Разобрать отложенные сигналы по порядку, если шаг и рассылка закончились</summary>
        internal static void DrainSignals()
        {
            while (Signals.Count > 0 && !InStep && !BattleBus.IsNotifying)
            {
                var signal = Signals[0];
                Signals.RemoveAt(0);
                _stepDepth++;
                try
                {
                    Invoke(signal);
                }
                finally
                {
                    _stepDepth--;
                }
            }
        }

        /// <summary>«Выключен» → «ожидание подтверждения»: отложенный снимок, сторож (конфиг допустим)</summary>
        /// <param name="snapshot">Снимок из сохранения</param>
        internal static void EnterAwaiting(BattleSnapshot snapshot)
        {
            if (!Check(BattleState.AwaitingConfirmation))
                return;

            var previous = Data.State;
            BattleSnapshotController.Accept(snapshot);
            Data.SetState(BattleState.AwaitingConfirmation);
            var config = BattleConfigController.Get();
            if (config != null)
                BattleWatchdog.Start(config.WatchdogSeconds);
            else
                BattleTools.Error("Сторож простоя не запущен: настройки боя недопустимы.");
            Announce(previous, BattleState.AwaitingConfirmation);
        }

        /// <summary>
        /// В «загрузку»: регистрация ростера, последним снимком становится загружаемый, расширения, процесс, этап,
        /// сторож, оповещение. Регистрация ростера не удалась — отказ, ничего не записано
        /// </summary>
        /// <param name="process">Процесс загрузки</param>
        /// <param name="watchdogSeconds">Время сторожа, с</param>
        /// <param name="source">
        /// Загружаемый снимок: до конца загрузки и после её срыва бой отдаёт сохранению его; null — бой из состава,
        /// отложенный снимок отбрасывается
        /// </param>
        /// <param name="extensions">Расширения этого боя: стоят в модели уже к оповещению</param>
        /// <returns>Бой в «загрузке» с этим процессом после оповещения</returns>
        internal static bool EnterLoading(BattleProcess process, float watchdogSeconds, BattleSnapshot source,
            IReadOnlyDictionary<Type, IBattleExtension> extensions)
        {
            if (!Check(BattleState.Loading) || !RegisterRoster())
                return false;

            var previous = Data.State;
            BattleRoster.Instance.Rebuild();
            if (source != null)
                BattleSnapshotController.Accept(source);
            else
                BattleSnapshotController.Discard();
            Data.SetExtensions(extensions);
            Data.SetCurrentProcess(process);
            Data.SetState(BattleState.Loading);
            BattleWatchdog.Start(watchdogSeconds);
            Announce(previous, BattleState.Loading);
            return IsCurrent(process, BattleState.Loading);
        }

        /// <summary>
        /// «Загрузка» → «бой» (победителя нет) или «конец игры»: снимок собирается до записи (загруженный — как есть;
        /// ImpactWave занят — без снимка, его соберёт ближайший простой), затем повторная сверка, процесс снимается,
        /// снимок, этап и победитель, оповещение. Процесс не текущий или остановлен — ничего не делается
        /// </summary>
        /// <param name="process">Завершившийся процесс</param>
        /// <param name="winner">Номер стороны-победителя; <see cref="BattleData.NoWinner"/> — бой идёт</param>
        /// <param name="loaded">Загруженный снимок; null — собрать снимок</param>
        internal static void CompleteLoading(BattleProcess process, int winner, BattleSnapshot loaded)
        {
            if (!IsCurrent(process, BattleState.Loading))
                return;

            var target = winner == BattleData.NoWinner ? BattleState.Battle : BattleState.EndGame;
            var snapshot = loaded ?? BattleSnapshotController.CaptureOnIdle(target, winner);
            if (!IsCurrent(process, BattleState.Loading) || !Check(target))
                return;

            Data.SetCurrentProcess(null);
            if (snapshot != null)
                BattleSnapshotController.Accept(snapshot);
            if (target == BattleState.EndGame)
                Data.SetEndGame(winner);
            else
                Data.SetState(BattleState.Battle);
            BattleRoster.Instance.Rebuild();
            Announce(BattleState.Loading, target);
        }

        /// <summary>
        /// «Бой» → «конец игры»: снимок собирается до записи, затем повторная сверка; заявки снимаются (оставшиеся —
        /// предупреждение), победитель, снимок (не собрался — остаётся прежний), оповещение
        /// </summary>
        /// <param name="winner">Номер стороны-победителя</param>
        internal static void EnterEndGame(int winner)
        {
            var previous = Data.State;
            if (!Check(BattleState.EndGame))
                return;

            var snapshot = BattleSnapshotController.CaptureOnIdle(BattleState.EndGame, winner);
            if (Data.State != previous || !Check(BattleState.EndGame))
                return;

            if (Data.PendingExiles.Count > 0)
                BattleTools.Warning("Заявки изгнания сняты: бой перешёл в «конец игры» раньше их применения.");
            if (Data.PendingWinner != BattleData.NoWinner && Data.PendingWinner != winner)
                BattleTools.Warning($"Заявка исхода (победитель {Data.PendingWinner}) снята: бой перешёл в «конец " +
                                    $"игры» с победителем {winner}.");
            Data.SetEndGame(winner);
            if (snapshot != null)
                BattleSnapshotController.Accept(snapshot);
            Announce(previous, BattleState.EndGame);
        }

        /// <summary>«Конец игры» → «сохранение»: процесс переноса, этап, оповещение</summary>
        /// <param name="process">Процесс переноса</param>
        /// <returns>Бой в «сохранении» с этим процессом после оповещения</returns>
        internal static bool EnterSaving(BattleProcess process)
        {
            if (!Check(BattleState.Saving))
                return false;

            Data.SetCurrentProcess(process);
            Data.SetState(BattleState.Saving);
            Announce(BattleState.EndGame, BattleState.Saving);
            return IsCurrent(process, BattleState.Saving);
        }

        /// <summary>Перенос завершён: «сохранение» → «выключен»</summary>
        /// <param name="process">Завершившийся процесс переноса</param>
        internal static void CompleteSaving(BattleProcess process)
        {
            if (IsCurrent(process, BattleState.Saving))
                EnterOff(false);
        }

        /// <summary>
        /// В «выключен»: сторож стоп, признак превью опущен, ростер снят, модель сброшена (процесс остановлен),
        /// оповещение, затем снятие сбоя ImpactWave (если просили). Из «выключен» — только снятие сбоя, без оповещения
        /// </summary>
        /// <remarks>
        /// Признак превью опускается до снятия ростера: опускание завершает действия превью, а им ещё нужны пешки. Изнутри
        /// кадра расчёта ImpactWave признак не переключает (ошибка ImpactWave в лог) — тогда он опускается на следующем
        /// кадре приложения; до этого новый бой не начинается. В сбое ImpactWave признак опускает снятие сбоя.
        /// <para>Сбой снимается после оповещения: снятие синхронно поднимает простой ImpactWave, и подписчик простоя мог бы
        /// начать новый бой раньше, чем подписчики боя узнают о «выключен». Изнутри оповещения ImpactWave о сбое
        /// снятие отклоняется (ошибка ImpactWave в лог) — тогда один повтор на следующем кадре, если бой ещё
        /// выключен и ImpactWave в сбое.</para>
        /// <para>Бой выключился посреди расчёта — расчёт доигрывает без ростера, и его логика ещё может упасть. Такой
        /// сбой снимает <see cref="ResetFaultAfterOff"/>, иначе новый бой не начался бы до следующего выхода игры</para>
        /// </remarks>
        /// <param name="resetFault">Снять сбой ImpactWave — выход игры в «выключено»</param>
        internal static void EnterOff(bool resetFault)
        {
            var previous = Data.State;
            BattleWatchdog.Stop();
            var isPreviewLeft = previous != BattleState.Off && !ImpactWaveBus.IsFaulted && !LowerPreview();
            if (_rosterRegistered)
            {
                _rosterRegistered = false;
                PawnRosterController.Unregister(BattleRoster.Instance);
            }

            BattleRoster.Instance.Clear();
            Data.SetOff();
            if (previous != BattleState.Off)
            {
                _isWaveTail = ImpactWaveBus.IsBusy && !ImpactWaveBus.IsFaulted;
                Announce(previous, BattleState.Off);
            }

            var isFaultLeft = resetFault && ImpactWaveBus.IsFaulted && !ImpactWaveBus.ResetFault();
            if (isPreviewLeft || isFaultLeft)
                RetryRelease();
        }

        /// <summary>
        /// Сбой ImpactWave в «выключен»: расчёт остался от выключенного боя — снять сбой на следующем кадре (изнутри
        /// оповещения о сбое снятие отклоняется); чужой расчёт — ничего, его сбой боя не касается
        /// </summary>
        internal static void ResetFaultAfterOff()
        {
            if (!_isWaveTail)
                return;

            _isWaveTail = false;
            BattleTools.Error("Расчёт выключенного боя прерван сбоем ImpactWave — сбой снимается на следующем кадре.");
            RetryRelease();
        }

        /// <summary>Простой ImpactWave: расчёт, оставшийся от выключенного боя, закончился</summary>
        internal static void NoteIdle() => _isWaveTail = false;

        /// <summary>В «Отказ» из любого этапа, кроме «выключен» и «отказ»; причина — первая</summary>
        /// <param name="reason">Причина</param>
        internal static void EnterFaulted(BattleFailureReason reason)
        {
            if (!Check(BattleState.Faulted))
                return;

            var previous = Data.State;
            Data.SetFaulted(reason);
            BattleWatchdog.Stop();
            if (previous == BattleState.Loading)
                BattleRoster.Instance.Rebuild();
            Announce(previous, BattleState.Faulted);
        }

        /// <summary>
        /// «Выключен» → «отказ»: непригодный снимок — битый снимок из сохранения, битая строка или неготовые слоты при
        /// старте из строки
        /// </summary>
        /// <param name="reason">Причина</param>
        internal static void EnterFaultedFromOff(BattleFailureReason reason)
        {
            if (Data.State != BattleState.Off)
            {
                BattleTools.Error($"Переход «{Data.State}» → «{BattleState.Faulted}» по непригодному снимку не по " +
                                  "таблице состояний.");
                return;
            }

            Data.SetFaulted(reason);
            Announce(BattleState.Off, BattleState.Faulted);
        }

        /// <summary>Запустить процесс через загрузчик; исключение запуска текущего процесса — «Отказ»</summary>
        /// <param name="process">Процесс</param>
        internal static void RunProcess(BattleProcess process) => RunAsync(process).Forget();

        /// <summary>
        /// Сброс на старте сессии: очередь сигналов, признаки регистрации ростера и оставшегося расчёта, повтор
        /// освобождения ImpactWave, модель боя в «выключен» — без оповещения
        /// </summary>
        internal static void ResetSession()
        {
            Signals.Clear();
            _rosterRegistered = false;
            _isWaveTail = false;
            _stepDepth = 0;
            StopReleaseRetry();
            Data.SetOff();
        }

        /// <summary>
        /// Опустить признак превью. Исключение — в лог: ImpactWave отказал изнутри кадра расчёта либо бросил подписчик
        /// признака, когда признак уже опущен
        /// </summary>
        /// <returns>Признак опущен; нет — ImpactWave отказал</returns>
        private static bool LowerPreview()
        {
            if (!ImpactWaveBus.IsPreview)
                return true;

            try
            {
                ImpactWaveBus.SetPreview(false);
            }
            catch (Exception exception)
            {
                BattleTools.Error($"Опускание признака превью при выключении боя прервано исключением: {exception}");
            }

            return !ImpactWaveBus.IsPreview;
        }

        /// <summary>
        /// Освободить ImpactWave на следующем кадре приложения — один раз, если бой ещё выключен: снять сбой (он же
        /// опускает признак превью), сбоя нет — опустить признак
        /// </summary>
        private static void RetryRelease()
        {
            StopReleaseRetry();
            _releaseRetry = new CancellationTokenSource();
            RetryReleaseAsync(_releaseRetry.Token).Forget();
        }

        private static void StopReleaseRetry()
        {
            if (_releaseRetry == null)
                return;

            _releaseRetry.Cancel();
            _releaseRetry.Dispose();
            _releaseRetry = null;
        }

        private static async UniTaskVoid RetryReleaseAsync(CancellationToken token)
        {
            try
            {
                if (await UniTask.NextFrame(token).SuppressCancellationThrow())
                    return;
                Signal(() =>
                {
                    if (Data.State != BattleState.Off)
                        return;
                    if (ImpactWaveBus.IsFaulted ? !ImpactWaveBus.ResetFault() : !LowerPreview())
                        BattleTools.Error("Сбой ImpactWave не снят или признак превью не опущен и повторно — следующий " +
                                          "бой до этого не стартует.");
                });
            }
            catch (Exception exception)
            {
                BattleTools.Error($"Повтор освобождения ImpactWave прерван исключением: {exception}");
            }
        }

        private static async UniTaskVoid RunAsync(BattleProcess process)
        {
            try
            {
                await Loader.RunAlone(process);
            }
            catch (Exception exception)
            {
                if (ReferenceEquals(Data.CurrentProcess, process) && !process.IsPaused)
                    BattleFaultController.Fail(BattleFailureSource.BattleException,
                        "запуск процесса боя прерван исключением", exception);
                else
                    BattleTools.Error($"Загрузчик бросил исключение после процесса боя: {exception}");
            }
        }

        private static bool RegisterRoster()
        {
            try
            {
                if (!PawnRosterController.Register(BattleRoster.Instance))
                    return false;
            }
            catch (Exception exception)
            {
                BattleTools.Error($"Регистрация ростера боя не удалась: {exception}");
                return false;
            }

            _rosterRegistered = true;
            return true;
        }

        private static void Announce(BattleState previous, BattleState next)
        {
            var exception = BattleBus.NotifyStateChanged(previous, next);
            if (exception != null && next != BattleState.Faulted && next != BattleState.Off && Data.State == next)
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    "подписчик смены этапа боя бросил исключение", exception);
            DrainSignals();
        }

        private static bool IsCurrent(BattleProcess process, BattleState state) =>
            Data.State == state && ReferenceEquals(Data.CurrentProcess, process) && !process.IsPaused;

        private static bool Check(BattleState next)
        {
            var current = Data.State;
            if (IsAllowed(current, next))
                return true;

            BattleTools.Error($"Переход «{current}» → «{next}» не по таблице состояний боя.");
            return false;
        }

        private static bool IsAllowed(BattleState from, BattleState to) => to switch
        {
            BattleState.Off => true,
            BattleState.AwaitingConfirmation => from == BattleState.Off,
            BattleState.Loading => from == BattleState.Off || from == BattleState.AwaitingConfirmation,
            BattleState.Battle => from == BattleState.Loading,
            BattleState.EndGame => from == BattleState.Loading || from == BattleState.Battle,
            BattleState.Saving => from == BattleState.EndGame,
            BattleState.Faulted => from != BattleState.Off && from != BattleState.Faulted,
            _ => false
        };

        private static void Invoke(Action signal)
        {
            try
            {
                signal();
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    "обработка сигнала боя прервана исключением", exception);
            }
        }
    }
}
