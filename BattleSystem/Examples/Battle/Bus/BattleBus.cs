using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Controllers;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.Battle.Bus
{
    /// <summary>
    /// Шина боя — комплексная точка входа в систему боя, дополняемая подсистемами: модель только для чтения, события
    /// смены этапа и факта расчёта, операции боя и расширение настроек по типу. Каждая операция этой части — один вызов
    /// контроллера боя.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Шина — <c>partial</c>: подсистема боя (например, очередь ходов) добавляет свою часть файлами в своей
    /// папке, подключёнными к сборке боя через asmref. Часть подсистемы — только передача в её собственную сборку
    /// (слот обработчика, типы шва); правила — у подсистемы, свой раздел шины со своими правилами; внутренних типов
    /// боя часть не трогает. Подменяемость подсистемы архитектурой не закладывается: при смене её правил часть
    /// изымается вместе с подсистемой и заменяется новой до сборки и компиляции. Правила ниже относятся к операциям
    /// этого файла.</item>
    /// <item>Ответ операции: <c>true</c> — принята (исход и изгнание выполняются на ближайшем простое ImpactWave);
    /// <c>false</c> — отклонена с ошибкой в лог (неподходящее состояние, вызов из рассылки событий боя, поднятый признак
    /// превью, занятый ImpactWave, неверный вход) или бой ушёл в «Отказ» — что именно, видно по <c>Data.State</c>.</item>
    /// <item>Шаг боя выполняется целиком. Операции боя отклоняются из рассылки событий боя и изнутри шага боя — из
    /// кода, который бой вызвал сам (события пешки при пересчёте, снятие состояния, поставщик хода, адаптер,
    /// участник); исключение — заявки «изгнать» и «завершить исходом» вне рассылки. Нужное действие — на следующем
    /// кадре или по событию боя. Чтение модели доступно всегда.</item>
    /// <item>При поднятом признаке превью (<see cref="IsPreview"/>) операции отклоняются: превью бой не меняет. Опустить
    /// признак до операции — дело вызывающего. Логике, у которой в бою есть такая операция, нужна своя ветка пробы.
    /// Исключения — <see cref="Fault"/>, корни от Наблюдателя (правила — у <see cref="PlaceObserverRoot"/>) и бросок,
    /// который отказывает исключением. Изгнание, исход, положения пешек и снимок ждут, пока признак не опустят.</item>
    /// <item>Процессы боя (загрузка, перенос) идут через загрузчик, у которого один токен отмены на все запуски:
    /// старт боя обрывает чужую загрузку, а чужой запуск во время процесса боя уводит бой в «Отказ» («процесс прерван
    /// загрузчиком»; перенос остаётся частичным). Не запускать загрузки других систем, пока идёт процесс боя.</item>
    /// <item>Database загружена до старта боя — за этим следит вызывающий, процессы боя её не ждут. Черты пешек берутся
    /// из неё: рождение без нужной черты отказывает, а загрузка из сохранения пропускает черту с предупреждением и
    /// считается успешной — при незагруженной Database пешки остались бы совсем без черт.</item>
    /// <item>Подписчики событий сбрасываются при загрузке подсистем (<c>SubsystemRegistration</c>) — подписываться
    /// позже; подписчик-<c>MonoBehaviour</c> отписывается сам: статическое событие держит его живым.</item>
    /// </list>
    /// </remarks>
    public static partial class BattleBus
    {
        private static Action<BattleState, BattleState> _stateChanged;
        private static Action<object> _fact;
        private static Action<BasePawn> _exiled;
        private static Action<ImpactRootLog> _observerRootCompleted;
        private static Action _idle;

        /// <summary>Модель боя только для чтения: этап, победитель, основной индекс, причина отказа</summary>
        public static BattleData Data => BattleController.Data;

        /// <summary>
        /// Признак превью: поднят — параметры и счётчики пешек показывают ожидаемый результат (<c>Value</c>), опущен —
        /// настоящее положение. Настоящее читается всегда — <c>RealValue</c>. Переключает <see cref="SetPreview"/>
        /// </summary>
        /// <remarks>
        /// Тот же объект, что признак ImpactWave, а не копия. На старте сессии он создаётся заново: ссылку между сессиями не
        /// хранить. Подписчик по оповещению перечитывает значения; само значение признака берёт отсюда, а не из аргумента.
        /// </remarks>
        public static BoolData IsPreview => ImpactWaveBus.IsPreview;

        /// <summary>
        /// Поднять или опустить признак превью. Своих условий у боя нет: допустимые переходы и отказы — у
        /// <see cref="ImpactWaveBus.SetPreview"/>
        /// </summary>
        /// <remarks>
        /// Опускает тот, кто поднял; при выходе из боя поднятый признак опускает бой. По опусканию бой сразу обрабатывает
        /// отложенный простой, поэтому события <see cref="OnIdle"/>, <see cref="OnExiled"/> и <see cref="OnStateChanged"/>
        /// могут прийти изнутри этого вызова: поднимать признак снова из них нельзя, только на следующем кадре.
        /// </remarks>
        /// <param name="value"><c>true</c> — поднять, <c>false</c> — опустить</param>
        public static void SetPreview(bool value) => ImpactWaveBus.SetPreview(value);

        /// <summary>
        /// Смена этапа боя: прежний и новый этап. Приходит после записи перехода целиком — модель уже в новом
        /// состоянии.
        /// </summary>
        /// <remarks>
        /// Рассылка — по подписчику: исключение подписчика пишется в лог целиком, остальные подписчики его получают, а
        /// бой после рассылки уходит в «Отказ»; в рассылке о входе в «Отказ» исключение только пишется в лог.
        /// Подписка из рассылки действует со следующей рассылки. Переход в «Отказ» или «выключен» может прийти изнутри
        /// расчёта ImpactWave (исключение подписчика факта или выход игры в «выключено» из него): ImpactWave в этот
        /// момент занят, синхронный вызов корня из обработчика отклоняется — запускать расчёт асинхронно или позже. При
        /// поднятом признаке превью <c>Value</c> полей пешек отдаёт в обработчике итог превью, настоящие значения —
        /// <c>RealValue</c>.
        /// </remarks>
        public static event Action<BattleState, BattleState> OnStateChanged
        {
            add => _stateChanged += value;
            remove => _stateChanged -= value;
        }

        /// <summary>Факт расчёта: объект факта, который логика основы записала в приёмник фактов боя</summary>
        /// <remarks>
        /// Приходит изнутри расчёта. Исключение подписчика пишется в лог целиком, остальные подписчики факт получают,
        /// а бой уходит в «Отказ»; в расчёт исключение не уходит. Подписка из рассылки действует со следующей
        /// рассылки.
        /// </remarks>
        public static event Action<object> OnFact
        {
            add => _fact += value;
            remove => _fact -= value;
        }

        /// <summary>Изгнание применено: пешка вне списка доступных, её запись в индексе помечена изгнанной</summary>
        /// <remarks>
        /// Приходит из прохода простоя боя, по пешке на изгнанную, после перестройки доступных пешек. Исключение
        /// подписчика пишется в лог целиком, остальные подписчики событие получают, а бой уходит в «Отказ». Операции
        /// боя из обработчика отклоняются — действовать на следующем кадре. Поднимать признак превью — тоже: проход мог
        /// начаться из рассылки о его опускании, тогда подъём — исключение и «Отказ». Подписка из рассылки действует со
        /// следующей рассылки.
        /// </remarks>
        public static event Action<BasePawn> OnExiled
        {
            add => _exiled += value;
            remove => _exiled -= value;
        }

        /// <summary>
        /// Боевой корень от Наблюдателя завершён: журнал его кадров. Волны хода — его начало, конец, сдвиг времени, — у
        /// которых нет применения способности: изменения здоровья по кадрам для них отдаёт только это событие
        /// </summary>
        /// <remarks>
        /// Приходит на каждый корень один раз, до продолжения вызвавшего; значения параметров пешек уже опубликованы.
        /// Корень превью события не даёт. Статус корня — в журнале. Исключение подписчика пишется в лог целиком,
        /// остальные подписчики событие получают, а бой уходит в «Отказ». Операции боя из обработчика отклоняются.
        /// Подписка из рассылки действует со следующей рассылки.
        /// </remarks>
        public static event Action<ImpactRootLog> OnObserverRootCompleted
        {
            add => _observerRootCompleted += value;
            remove => _observerRootCompleted -= value;
        }

        /// <summary>
        /// Простой наступил, бой по нему ещё ничего не принял: изгнания, исход и снимок — после рассылки. Только в «бою»
        /// </summary>
        /// <remarks>
        /// Приходит в начале каждого прохода простоя: по простою ImpactWave, по опусканию признака превью и после заявки
        /// изгнания или исхода, принятой при свободном ImpactWave. При поднятом признаке прохода нет. Место для проверки,
        /// что подсистема готова к снимку: исключение подписчика пишется в лог целиком, остальные подписчики событие
        /// получают, а бой уходит в «Отказ», ничего не приняв. Подписчик поставил корень — проход ждёт следующего
        /// простоя, и событие придёт снова. Операции боя из обработчика отклоняются — действовать на следующем кадре.
        /// Поднимать признак превью — тоже: проход мог начаться из рассылки о его опускании, тогда подъём — исключение и
        /// «Отказ». Подписка из рассылки действует со следующей рассылки.
        /// </remarks>
        public static event Action OnIdle
        {
            add => _idle += value;
            remove => _idle -= value;
        }

        /// <summary>
        /// Старт из состава: из «выключен» или «ожидания подтверждения» (отложенный снимок отбрасывается) при
        /// свободном ImpactWave
        /// </summary>
        /// <param name="setup">Состав боя: участники сторон 0 и 1, не пусты, на стороне не больше максимума</param>
        public static bool StartFromSetup(BattleSetup setup) => BattleController.StartFromSetup(setup);

        /// <summary>
        /// Старт из строки сохранения — для альтернативных механик: только из «выключен», при свободном ImpactWave.
        /// Битая строка или неготовые к снимку слоты (поставщик хода, адаптер) — «Отказ» прямо из «выключен»
        /// </summary>
        /// <param name="save">Строка снимка боя</param>
        public static bool StartFromSave(string save) => BattleController.StartFromSave(save);

        /// <summary>
        /// Подтверждение загрузки боя из снимка, отложенного при загрузке игры: только из «ожидания подтверждения»,
        /// при свободном ImpactWave. Поставщик хода и адаптер участника регистрируются до подтверждения
        /// </summary>
        public static bool ConfirmLoad() => BattleController.ConfirmLoad();

        /// <summary>Завершение боя исходом: только в «бою»; выполняется на ближайшем простое ImpactWave</summary>
        /// <param name="winnerSide">Номер стороны-победителя: 0 или 1</param>
        public static bool Finish(int winnerSide) => BattleController.Finish(winnerSide);

        /// <summary>
        /// Изгнание пешки из боя: только в «бою»; выполняется на ближайшем простое ImpactWave, необратимо. Запись
        /// остаётся в модели до конца боя, расчёт пешку больше не обрабатывает; при загрузке боя из снимка изгнанная
        /// проходит подготовку вместе с остальными и уходит из расчёта на выходе из «загрузки»
        /// </summary>
        /// <param name="pawn">Пешка этого боя</param>
        public static bool Exile(BasePawn pawn) => BattleController.Exile(pawn);

        /// <summary>
        /// Сохранение итога: только в «конце игры» — перенос состояния пешек участникам. Нет снимка «конца игры» —
        /// при свободном ImpactWave он собирается заново; не собрался или ImpactWave занят — отказ операции
        /// </summary>
        public static bool Save() => BattleController.Save();

        /// <summary>Откат: только в «конце игры» — выключение без переноса</summary>
        public static bool Rollback() => BattleController.Rollback();

        /// <summary>
        /// Перевод боя в «Отказ» дочерней системой. В «выключен» — отклоняется с логом; в «Отказе» — причина не
        /// меняется, вторая пишется в лог; изнутри шага боя и из рассылки — отклоняется с логом
        /// </summary>
        /// <param name="text">Текст причины</param>
        /// <param name="exception">Исключение; null — нет</param>
        public static bool Fault(string text, Exception exception = null) => BattleController.Fault(text, exception);

        /// <summary>
        /// Регистрация поставщика состояния хода — в любом состоянии, один раз за сессию: поставщик один и живёт всю
        /// сессию; снятия регистрации нет, повторная регистрация отклоняется
        /// </summary>
        /// <param name="provider">Поставщик состояния хода</param>
        public static bool RegisterTurnStateProvider(ITurnStateProvider provider) =>
            BattleController.RegisterTurnStateProvider(provider);

        /// <summary>
        /// Регистрация адаптера участника — в любом состоянии, один раз за сессию: адаптер один и живёт всю сессию;
        /// снятия регистрации нет, повторная регистрация отклоняется
        /// </summary>
        /// <param name="adapter">Адаптер участника</param>
        public static bool RegisterParticipantAdapter(IBattleParticipantAdapter adapter) =>
            BattleController.RegisterParticipantAdapter(adapter);

        /// <summary>
        /// Регистрация поставщика носителя Наблюдателя — в любом состоянии, один раз за сессию на поставщика: поставщик
        /// живёт всю сессию, снятия регистрации нет, повторная регистрация того же поставщика отклоняется. Носитель
        /// берётся у поставщика на каждый бой, первым шагом процесса загрузки; зарегистрированный позже войдёт в
        /// следующий бой
        /// </summary>
        /// <param name="provider">Поставщик носителя</param>
        public static bool RegisterObserverCarrierProvider(IObserverCarrierProvider provider) =>
            BattleController.RegisterObserverCarrierProvider(provider);

        /// <summary>
        /// Корень от Наблюдателя — обезличенная волна, не связанная с конкретной пешкой: только в «бою», вне рассылки
        /// событий боя и шага боя. Передаётся в постановку корня основы от служебной пешки без решений боя
        /// </summary>
        /// <remarks>
        /// Цели — пешки основного индекса; Наблюдатель целью не бывает — волна без пешки-адресата ставится операцией
        /// <see cref="PlaceObserverSelfRoot"/>. Реакции черт целей получают источником
        /// Наблюдателя: логики распознают его по маркеру Vocabulary <c>IImpersonalSource</c> и не действуют по нему
        /// как по пешке. Эта операция — единственный путь корня от Наблюдателя, а регистрация поставщика — единственный
        /// путь его носителей: логика, получившая Наблюдателя источником или участником, не вызывает над ним команд
        /// основы. Это контракт потребителей — бой его не проверяет.
        /// <para>При поднятом признаке превью корень — тоже превью: настоящих значений не меняет, а его продолжение не должно
        /// менять ничего, кроме волновых счётчиков. Признак опустили раньше его конца — продолжение получает лог со
        /// статусом «отменён».</para>
        /// </remarks>
        /// <param name="executor">Носитель вызывающей системы — от её поставщика, действует на Наблюдателе</param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="targets">Цели — пешки основного индекса</param>
        /// <param name="executorData">Данные исполнителя — первая запись журнала кадра; null — без записи</param>
        /// <param name="onComplete">Продолжение вызвавшего; может отсутствовать</param>
        /// <returns>Ссылка на корень; пусто — отказ (ошибка в лог) или бой ушёл в «Отказ»</returns>
        public static RootView PlaceObserverRoot(ILogicCarrier executor, string callKind,
            IReadOnlyList<BasePawn> targets, object executorData, Action<ImpactRootLog> onComplete) =>
            BattleController.PlaceObserverRoot(executor, callKind, targets, executorData, onComplete);

        /// <summary>
        /// Корень от Наблюдателя без адресата — обезличенная волна, у которой нет пешки-адресата: правила те же, что у
        /// <see cref="PlaceObserverRoot"/>; фактическую цель бой подставляет сам — Наблюдателя
        /// </summary>
        /// <remarks>
        /// Капсула действует только на Наблюдателя; реакции собираются со всего ростера, как у любой волны. Логики
        /// распознают «адресата нет» по маркеру Vocabulary <c>IImpersonalSource</c> на цели; кому адресовано событие,
        /// вызывающий передаёт в данных исполнителя. Ссылка на Наблюдателя наружу не выходит.
        /// </remarks>
        /// <param name="executor">Носитель вызывающей системы — от её поставщика, действует на Наблюдателе</param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="executorData">Данные исполнителя — первая запись журнала кадра; null — без записи</param>
        /// <param name="onComplete">Продолжение вызвавшего; может отсутствовать</param>
        /// <returns>Ссылка на корень; пусто — отказ (ошибка в лог) или бой ушёл в «Отказ»</returns>
        public static RootView PlaceObserverSelfRoot(ILogicCarrier executor, string callKind, object executorData,
            Action<ImpactRootLog> onComplete) =>
            BattleController.PlaceObserverSelfRoot(executor, callKind, executorData, onComplete);

        /// <summary>
        /// Бросок — случайность боя для его правил: логик черт и способностей, расчёта урона, ИИ. Считает логика броска
        /// из настроек боя, результат готов сразу; каждый бросок — запись журнала <c>Data.Rolls.Journal</c>
        /// </summary>
        /// <remarks>
        /// Показ и журнал боя не бросают: лишний бросок сдвигает ряд, и бой перестаёт повторяться. При загрузке из
        /// сохранения броски запускаются после подготовки пешек — в подготовке бросать нельзя, значения
        /// восстанавливаются. Отказ — исключение, а не ответ: из логики расчёта оно уводит бой в «Отказ».
        /// <para>При поднятом признаке превью случай не разыгрывается: бросок — исключение.</para>
        /// </remarks>
        /// <param name="input">Вход; смысл чисел — в описании выбранной логики броска</param>
        /// <returns>Результат броска</returns>
        /// <exception cref="InvalidOperationException">
        /// Броски не запущены, вызов из рассылки событий боя или поднят признак превью
        /// </exception>
        public static byte Roll(params byte[] input) => BattleRollController.Roll(input);

        /// <summary>Расширение настроек боя по точному типу</summary>
        /// <typeparam name="T">Конкретный тип расширения</typeparam>
        /// <returns>Расширение; null — расширения нет или ассет настроек недопустим (ошибки в лог)</returns>
        public static T GetExtension<T>() where T : BattleConfigExtension => Config?.GetExtension<T>();

        /// <summary>
        /// Проверенный ассет настроек боя — для частей шины подсистем, читающих свои partial-части настроек; null —
        /// ассета нет или он недопустим (ошибки в лог)
        /// </summary>
        internal static BattleSystemBattleSettings Config => BattleConfigController.Get();

        /// <summary>Идёт рассылка события боя — операции боя из неё отклоняются</summary>
        internal static bool IsNotifying { get; private set; }

        /// <summary>Разослать смену этапа; вызывает только контроллер боя после записи перехода</summary>
        /// <param name="previous">Прежний этап</param>
        /// <param name="next">Новый этап</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyStateChanged(BattleState previous, BattleState next) =>
            Notify(_stateChanged, nameof(OnStateChanged),
                subscriber => ((Action<BattleState, BattleState>)subscriber)(previous, next));

        /// <summary>Разослать факт расчёта; вызывает только приёмник фактов боя</summary>
        /// <param name="fact">Объект факта</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyFact(object fact) =>
            Notify(_fact, nameof(OnFact), subscriber => ((Action<object>)subscriber)(fact));

        /// <summary>Разослать «изгнание применено»; вызывает только применение изгнаний</summary>
        /// <param name="pawn">Изгнанная пешка</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyExiled(BasePawn pawn) =>
            Notify(_exiled, nameof(OnExiled), subscriber => ((Action<BasePawn>)subscriber)(pawn));

        /// <summary>Разослать «корень от Наблюдателя завершён»; вызывает только постановка корня от Наблюдателя</summary>
        /// <param name="log">Журнал корня</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyObserverRootCompleted(ImpactRootLog log) =>
            Notify(_observerRootCompleted, nameof(OnObserverRootCompleted),
                subscriber => ((Action<ImpactRootLog>)subscriber)(log));

        /// <summary>Разослать «простой, бой ещё ничего не принял»; вызывает только обработка простоя</summary>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyIdle() =>
            Notify(_idle, nameof(OnIdle), subscriber => ((Action)subscriber)());

        /// <summary>
        /// Рассылка по подписчику под признаком <see cref="IsNotifying"/> (прежнее значение восстанавливается):
        /// каждое исключение подписчика — в лог целиком, первое — ответом
        /// </summary>
        /// <param name="subscribers">Подписчики на момент рассылки</param>
        /// <param name="eventName">Имя события — для сообщения в лог</param>
        /// <param name="invoke">Вызов одного подписчика</param>
        private static Exception Notify(Delegate subscribers, string eventName, Action<Delegate> invoke)
        {
            if (subscribers == null)
                return null;

            Exception first = null;
            var wasNotifying = IsNotifying;
            IsNotifying = true;
            try
            {
                foreach (var subscriber in subscribers.GetInvocationList())
                {
                    try
                    {
                        invoke(subscriber);
                    }
                    catch (Exception exception)
                    {
                        BattleTools.Error($"{eventName} subscriber failed: {exception}");
                        first ??= exception;
                    }
                }
            }
            finally
            {
                IsNotifying = wasNotifying;
            }

            return first;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            _stateChanged = null;
            _fact = null;
            _exiled = null;
            _observerRootCompleted = null;
            _idle = null;
            IsNotifying = false;
        }
    }
}
