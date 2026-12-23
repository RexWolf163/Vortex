using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Controllers;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;
using Vortex.Core.System.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Bus
{
    /// <summary>
    /// Шина системы сцепленных воздействий: вызов корня — синхронный или асинхронный (с обработчиками итога), признаки
    /// занятости и сбоя только на чтение, снятие сбоя, сброс состояния на старте сессии и подключение драйвера. Каждый
    /// метод вызова — один вызов операции контроллера расчёта.
    /// </summary>
    /// <remarks>
    /// Вход вызова: источник, цели, метаданные, необязательный токен прерывания. Система не готова (драйвер не
    /// подключён — выключен в конфигурации драйверов — или ещё не подключён в этой сессии, например при вызове из
    /// <c>Awake</c> первой сцены) — ошибка в лог и исключение вызывающему; дождаться готовности — <c>OnInit</c>. Неверный
    /// вход (пустой источник, источник без капсулы, пустые цели) и сбой — так же. Пропавшая цель (<c>null</c> в
    /// списке) допустима — её обрабатывает капсула. Запуск — только с главного потока. Состояние сбрасывается на старте
    /// сессии драйвером, до кода потребителя сцены (запускать из <c>SubsystemRegistration</c> нельзя); тип драйвера
    /// задан белым списком конфигурации драйверов, драйвер подключается один раз за сессию.
    /// </remarks>
    public sealed class ImpactWaveBus : SystemController<ImpactWaveBus, IImpactWaveDriver>
    {
        /// <summary>
        /// Асинхронный вызов корня: расчёт не начинается до возврата из вызова. Свободный оркестратор стартует разбор на
        /// следующем кадре приложения; при занятом корень встаёт в конец очереди и стартует в свою очередь, без пропуска
        /// кадра.
        /// </summary>
        /// <param name="source">Источник корневого кадра.</param>
        /// <param name="targets">Цели корневого кадра; список копируется.</param>
        /// <param name="metadata">Метаданные корневого кадра.</param>
        /// <param name="onLog">Получает лог корня со статусом. Обязателен.</param>
        /// <param name="onFailed">
        /// Получает исключение, из-за которого лога не будет: своё — капсулы или реакции этого корня — либо сбой, в который
        /// система вошла раньше его старта. Обязателен: система исключение не обрабатывает и сама в лог не пишет.
        /// </param>
        /// <param name="token">Токен прерывания: итог — лог со статусом «отменён токеном».</param>
        /// <param name="kind">Вид расчёта.</param>
        /// <remarks>
        /// Срабатывает ровно один из обработчиков, один раз, до старта следующего корня очереди. При сбросе состояния на
        /// старте сессии — ни один. Исключение обработчика перехватывается и пишется в лог ошибок: на расчёт и на остальные
        /// корни оно не влияет. Вызов из обработчика ставит корень в конец очереди.
        /// <para>Корень вида <see cref="CalculationKind.Preview"/> настоящих значений не меняет: итоги кадров пишутся в
        /// слоты превью полей, записи лога показывают изменение слотов. Слоты всех участников перед первым таким корнем
        /// сбрасывает вызывающий (<c>ResetPreview</c>). Лог приходит вне области превью: чтобы читать слоты в
        /// обработчике, откройте <see cref="OpenPreview"/>.</para>
        /// <para>Из открытой области превью — в кадре корня превью или под <see cref="OpenPreview"/> — ставится только
        /// корень превью: вызов без вида там ошибка в лог и исключение. После <c>await</c> в обработчике область уже
        /// закрыта, и такой вызов ставит обычный корень.</para>
        /// </remarks>
        public static void RunQueued(IImpactSource source, IReadOnlyList<IImpactParticipant> targets, object metadata,
            Action<ImpactRootLog> onLog, Action<Exception> onFailed, CancellationToken token = default,
            CalculationKind kind = CalculationKind.Live) =>
            ImpactWaveController.RunQueued(source, targets, metadata, onLog, onFailed, token, kind);

        /// <summary>
        /// Открывает область превью вне кадра: до закрытия области значения полей и счётчиков читаются из слотов превью.
        /// Нужна коду, который продолжает расчёт превью между корнями. Внутри кадра, в сбое и при свободном оркестраторе —
        /// ошибка в лог и исключение. Итог превью после его последнего корня читают без области — <c>GetPreview</c>.
        /// </summary>
        /// <remarks>Только через <c>using</c>: <c>using var scope = ImpactWaveBus.OpenPreview();</c></remarks>
        public static CalculationScope OpenPreview() => ImpactWaveController.OpenPreview();

        /// <summary>
        /// Открыта область превью: поля и счётчики читаются из слотов — идёт кадр корня превью или код внутри
        /// <see cref="OpenPreview"/>.
        /// </summary>
        public static bool IsPreviewRead => ImpactWaveState.IsPreviewRead;

        /// <summary>
        /// Синхронный вызов корня — атомарное воздействие: его цепочка считается без уступок до возврата. При занятом
        /// оркестраторе или из оповещения о простое — ошибка в лог и «нет».
        /// </summary>
        /// <param name="source">Источник корневого кадра.</param>
        /// <param name="targets">Цели корневого кадра; список копируется.</param>
        /// <param name="metadata">Метаданные корневого кадра.</param>
        /// <param name="onLog">
        /// Получает лог корня до оповещения о простое и до возврата из вызова. Обязателен.
        /// </param>
        /// <returns>Корень посчитан; нет — вызов отклонён, обработчик не вызван</returns>
        /// <remarks>
        /// Корни, поставленные асинхронно по ходу расчёта или из обработчика, в этот вызов не входят: система остаётся
        /// занятой, их разбор стартует на следующем кадре приложения. Исключение капсулы или реакции пробрасывается
        /// вызывающему, обработчик не вызывается. Исключение обработчика тоже пробрасывается, расчёт к этому моменту
        /// завершён. Вид расчёта — всегда обычный: превью ставится только асинхронно.
        /// </remarks>
        public static bool RunImmediate(IImpactSource source, IReadOnlyList<IImpactParticipant> targets,
            object metadata, Action<ImpactRootLog> onLog) =>
            ImpactWaveController.RunImmediate(source, targets, metadata, onLog);

        /// <summary>Подписчики смены занятости — собственный список шины, отдельно от реактива состояния.</summary>
        private static Action _busyChanged;

        /// <summary>Подписчики снятия сбоя — собственный список шины; на старте сессии не очищается.</summary>
        private static Action _faultReset;

        /// <summary>Подписчики входа в сбой — собственный список шины; очищается на старте сессии.</summary>
        private static Action _faulted;

        static ImpactWaveBus() => ImpactWaveState.Busy.OnUpdate += NotifyBusyChanged;

        /// <summary>
        /// Признак занятости: идёт разбор корней или корень ждёт в очереди — в том числе в кадре ожидания отложенного
        /// старта и в момент выдачи лога последнего корня. <c>false</c> — очередь пуста.
        /// </summary>
        /// <remarks>
        /// <c>false</c> на старте сессии; <c>true</c> сразу после асинхронного вызова со свободного оркестратора —
        /// синхронный вызов в том же кадре отклоняется. После исключения капсулы или реакции остаётся <c>true</c> до
        /// снятия сбоя (<see cref="ResetFault"/>) или старта следующей сессии; система в это время в сбое
        /// (<see cref="IsFaulted"/>) — вызовы громко отклоняются.
        /// </remarks>
        public static bool IsBusy => ImpactWaveState.Busy.Value;

        /// <summary>
        /// Признак сбоя: исключение капсулы, реакции или драйвера остановило разбор. В сбое <see cref="IsBusy"/> остаётся
        /// <c>true</c>, простоя нет, вызовы корней отклоняются громко — до <see cref="ResetFault"/> или старта следующей
        /// сессии.
        /// </summary>
        public static bool IsFaulted => ImpactWaveState.FaultCause != null;

        /// <summary>Причина сбоя — исключение, остановившее разбор; <c>null</c> — сбоя нет.</summary>
        public static Exception FaultCause => ImpactWaveState.FaultCause;

        /// <summary>
        /// Вход в сбой: приходит синхронно из разбора, вошедшего в сбой, после снятия ожидающих корней и до возврата
        /// исключения владельцу корня. Причина — <see cref="FaultCause"/>.
        /// </summary>
        /// <remarks>
        /// Исключение подписчика перехватывается и пишется в лог ошибок. Вызовы корней из оповещения отклоняются (система
        /// в сбое), <see cref="ResetFault"/> из оповещения — тоже. На старте сессии список подписчиков очищается:
        /// подписываться — после старта сессии.
        /// </remarks>
        public static event Action OnFaulted
        {
            add => _faulted += value;
            remove => _faulted -= value;
        }

        /// <summary>
        /// Снять сбой: состояние оркестратора сбрасывается так же, как на старте сессии, затем рассылается
        /// <see cref="OnFaultReset"/>, последним снимается занятость (<see cref="OnBusyChanged"/> — переход в простой).
        /// Только из сбоя и не во время входа в него: не из оповещения <see cref="OnFaulted"/> и не из обработчиков корней,
        /// которые ждали в очереди и завершены исключением сбоя.
        /// </summary>
        /// <remarks>
        /// Модели участников сорванного расчёта не восстанавливаются и остаются в промежуточном состоянии — их
        /// выбрасывают. Готовность системы, драйвер и подписчики занятости не сбрасываются.
        /// </remarks>
        /// <returns>Сбой снят; нет — системы нет в сбое или вход в сбой ещё идёт (ошибка в лог)</returns>
        public static bool ResetFault() => ImpactWaveController.ResetFault(NotifyFaultReset);

        /// <summary>
        /// Снятие сбоя: зависимые системы сбрасывают своё состояние сорванного расчёта. Приходит синхронно из
        /// <see cref="ResetFault"/>, до снятия занятости.
        /// </summary>
        /// <remarks>
        /// Исключение подписчика перехватывается и пишется в лог ошибок. Список на старте сессии не очищается: зависимые
        /// системы подписываются при регистрации подсистем, до старта сессии, — повторную подписку делать отпиской и
        /// подпиской, без дублей. Корень, вызванный асинхронно из этого оповещения, оставляет систему занятой: разбор
        /// стартует на следующем кадре приложения. Порядок подписчиков не задан: часть зависимых систем к этому моменту
        /// может быть ещё не очищена, поэтому корень ставят после снятия сбоя — по простою.
        /// </remarks>
        public static event Action OnFaultReset
        {
            add => _faultReset += value;
            remove => _faultReset -= value;
        }

        /// <summary>Смена признака занятости; приходит только при смене значения. Текущее значение — <see cref="IsBusy"/>.</summary>
        /// <remarks>
        /// Оповещение приходит синхронно: из расчёта или из асинхронного вызова со свободного оркестратора (занятость
        /// поднимается в нём, корень к этому моменту уже в очереди). Исключение подписчика перехватывается и пишется в
        /// лог ошибок — на расчёт и на остальных подписчиков оно не влияет. Асинхронный вызов корня из оповещения о простое
        /// сразу делает систему занятой, разбор стартует на следующем кадре приложения. Оповещение об этом приходит внутри
        /// прежнего, поэтому подписчик, до которого простой дошёл позже, увидит в <see cref="IsBusy"/> уже <c>true</c>:
        /// простоя для него не было, он придёт после нового расчёта. Синхронный вызов из оповещения о простое отклоняется.
        /// На старте сессии список подписчиков очищается (подписчики прошлой сессии при входе в Play без перезагрузки домена
        /// не вызываются): подписываться — после старта сессии.
        /// </remarks>
        public static event Action OnBusyChanged
        {
            add => _busyChanged += value;
            remove => _busyChanged -= value;
        }

        /// <summary>Оповещение о смене занятости.</summary>
        private static void NotifyBusyChanged(bool _) => Notify(_busyChanged, nameof(OnBusyChanged));

        /// <summary>Оповещение о снятии сбоя.</summary>
        private static void NotifyFaultReset() => Notify(_faultReset, nameof(OnFaultReset));

        /// <summary>Оповещение о входе в сбой — вызывает только контроллер расчёта при входе в сбой.</summary>
        internal static void NotifyFaulted() => Notify(_faulted, nameof(OnFaulted));

        /// <summary>Оповещение подписчиков по одному; исключение подписчика — в лог ошибок.</summary>
        /// <param name="subscribers">Список подписчиков события</param>
        /// <param name="eventName">Имя события — для сообщения об исключении подписчика</param>
        private static void Notify(Action subscribers, string eventName)
        {
            if (subscribers == null)
                return;

            foreach (var subscriber in subscribers.GetInvocationList())
            {
                try
                {
                    ((Action)subscriber)();
                }
                catch (Exception exception)
                {
                    ImpactWaveTools.Error($"{eventName} subscriber failed: {exception}");
                }
            }
        }

        // ── Канал к драйверу (только для контроллера расчёта) ─────────────────────────────────────

        /// <summary>Начать срез бюджета: непрозрачная отметка подключённого драйвера.</summary>
        internal static long BeginSlice() => Driver.BeginSlice();

        /// <summary>Исчерпан ли бюджет среза, начатого отметкой <paramref name="sliceStart"/>.</summary>
        internal static bool IsBudgetExhausted(long sliceStart) => Driver.IsBudgetExhausted(sliceStart);

        /// <summary>Уступить выполнение до следующего кадра приложения.</summary>
        internal static UniTask YieldFrame() => Driver.YieldFrame();

        /// <summary>Подключение драйвера: подписка на старт сессии, снимок лимитов — в контроллер.</summary>
        protected override void OnDriverConnect()
        {
            Driver.OnSessionStart -= StartSession;
            Driver.OnSessionStart += StartSession;
            ImpactWaveController.Connect(Driver.GetLimits());
        }

        /// <summary>Отключение драйвера (новый экземпляр на старте следующей сессии): отписка от старта сессии.</summary>
        protected override void OnDriverDisconnect() => Driver.OnSessionStart -= StartSession;

        /// <summary>
        /// Старт сессии: готовность снимается, подписчики занятости и входа в сбой прошлой сессии отбрасываются,
        /// состояние оркестратора сбрасывается безусловно.
        /// </summary>
        private static void StartSession()
        {
            IsInit = false;
            _busyChanged = null;
            _faulted = null;
            ImpactWaveController.ResetSession();
        }
    }
}
