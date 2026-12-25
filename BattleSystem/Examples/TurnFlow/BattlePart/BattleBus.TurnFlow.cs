using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Battle.Bus
{
    /// <summary>
    /// Часть шины боя от очереди ходов: текущий ход, события начала и конца хода, заявка конца хода, прогноз следующих
    /// ходов, регистрация обработчика ходов и формула отсчёта из настроек боя. Только передача в очередь ходов —
    /// правила хода у неё.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Свой раздел правил: правила шага и рассылки боя сюда не относятся. События хода рассылаются своей
    /// рассылкой, без признака рассылки боя — из события начала исполнитель может действовать операциями боя.</item>
    /// <item>Обработчик ходов один на сессию; события поднимает только владелец ключа, выданного при его регистрации,
    /// — на своём шаге, вне шага и рассылки боя.</item>
    /// <item>Регистрация — после сброса сессии (<c>SubsystemRegistration</c>), иначе сброс её сотрёт.</item>
    /// </list>
    /// </remarks>
    public static partial class BattleBus
    {
        private const string TurnFlowSource = "BattleSystem.Examples.TurnFlow";

        private static readonly ICurrentTurn NoTurnView = new NoTurn();

        private static ITurnFlowHandler _turnHandler;
        private static object _turnOwnerKey;
        private static Action _turnStarted;
        private static Action _turnEnded;

        /// <summary>
        /// Текущий ход только для чтения; без обработчика ходов — «хода нет» (ключ и пешка пусты, сторона −1, вид
        /// <see cref="TurnKind.None"/>, ход не завершается)
        /// </summary>
        public static ICurrentTurn CurrentTurn => _turnHandler ?? NoTurnView;

        /// <summary>
        /// Начало хода: на начало рассылки <see cref="CurrentTurn"/> показывает ходящую пешку и вид хода
        /// </summary>
        /// <remarks>
        /// Рассылка — по подписчику, по снимку подписчиков: подписка из рассылки действует со следующей. Исключение
        /// подписчика пишется в лог, бой уходит в «Отказ». Операция боя у подписчика может вывести бой из «боя» прямо в
        /// рассылке: ход закрывается сразу, и следующие подписчики видят «хода нет» — подписчик, читающий ход,
        /// проверяет вид хода. Признак превью отсюда поднимают только в ходе «управление»: при пропуске сразу за
        /// рассылкой ставится волна конца хода, и поднятый признак уводит бой в «Отказ». Подписчик-<c>MonoBehaviour</c>
        /// отписывается сам: статическое событие держит его живым
        /// </remarks>
        public static event Action OnTurnStarted
        {
            add => _turnStarted += value;
            remove => _turnStarted -= value;
        }

        /// <summary>
        /// Конец хода: на начало рассылки <see cref="CurrentTurn"/> ещё показывает закончившую пешку; после рассылки
        /// хода нет. Пока бой не выходил из «боя», перед следующим началом хода приходит конец предыдущего; при выходе
        /// боя из «боя» посреди хода конца нет — о закрытии хода говорит смена этапа боя; после загрузки посреди хода
        /// начало приходит снова, без конца; после загрузки с павшей или изгнанной ходящей — конец без начала
        /// </summary>
        /// <remarks>Правила рассылки — как у <see cref="OnTurnStarted"/></remarks>
        public static event Action OnTurnEnded
        {
            add => _turnEnded += value;
            remove => _turnEnded -= value;
        }

        /// <summary>
        /// Заявка конца хода: ответ сразу, конец — на ближайшем простое ImpactWave и кадре; принятую сразу показывает
        /// <see cref="ICurrentTurn.IsEnding"/>. Без обработчика ходов — отказ с ошибкой в лог
        /// </summary>
        /// <remarks>
        /// Ключ запоминают в начале своего хода (<see cref="ICurrentTurn.Key"/> в <see cref="OnTurnStarted"/>), а не читают
        /// перед самым вызовом: тогда запоздалая заявка отклонится и не закроет следующий ход той же пешки. При
        /// поднятом признаке превью заявка отклоняется: опустить его до заявки — дело вызывающего
        /// </remarks>
        /// <param name="key">Ключ хода, который завершают</param>
        /// <returns>Заявка принята</returns>
        public static bool EndTurn(TurnKey key)
        {
            if (_turnHandler != null)
                return _turnHandler.EndTurn(key);
            TurnError("Заявка конца хода отклонена: обработчик ходов не зарегистрирован.");
            return false;
        }

        /// <summary>
        /// Прогноз следующих ходов: кто и в каком порядке пойдёт после текущего, если отсчёты, параметры и состав живых
        /// останутся нынешними. Считается при каждом вызове теми же правилами, что и настоящая очередь; в бой ничего не
        /// пишет. Без обработчика ходов — пусто с ошибкой в лог
        /// </summary>
        /// <remarks>
        /// Ходящей в начале списка нет: её отсчёт уже новый, и она стоит на своём следующем месте. При поднятом признаке
        /// превью параметры и живые — от пробы
        /// </remarks>
        /// <param name="count">Сколько ходов, от 0</param>
        /// <returns>Пешки по порядку ходов, повторы — обычны; бой не в «бою» или ходить некому — пусто</returns>
        /// <exception cref="ArgumentOutOfRangeException">Число ходов меньше 0</exception>
        /// <exception cref="InvalidOperationException">Формулы отсчёта нет, или её ответ меньше 1</exception>
        public static IReadOnlyList<ExamplePawn> GetTurnForecast(int count)
        {
            if (_turnHandler != null)
                return _turnHandler.GetForecast(count);
            TurnError("Прогноз ходов пуст: обработчик ходов не зарегистрирован.");
            return new ExamplePawn[0];
        }

        /// <summary>
        /// Регистрация обработчика ходов — в любом состоянии, один раз за сессию; снятия нет. Пустой обработчик или
        /// повторная регистрация — отказ с ошибкой в лог
        /// </summary>
        /// <param name="handler">Обработчик ходов</param>
        /// <param name="ownerKey">Ключ владельца для подъёма событий хода; при отказе — null</param>
        /// <returns>Обработчик зарегистрирован</returns>
        public static bool RegisterTurnFlowHandler(ITurnFlowHandler handler, out object ownerKey)
        {
            ownerKey = null;
            if (handler == null)
            {
                TurnError("Регистрация обработчика ходов отклонена: обработчик пуст.");
                return false;
            }

            if (_turnHandler != null)
            {
                TurnError("Регистрация обработчика ходов отклонена: обработчик уже зарегистрирован в этой сессии.");
                return false;
            }

            _turnHandler = handler;
            _turnOwnerKey = new object();
            ownerKey = _turnOwnerKey;
            return true;
        }

        /// <summary>
        /// Разослать начало хода; поднимает только владелец ключа. Первое исключение подписчика вызывающий передаёт в
        /// «Отказ» боя
        /// </summary>
        /// <param name="ownerKey">Ключ, выданный при регистрации обработчика</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        /// <exception cref="InvalidOperationException">Ключ не тот, что выдан при регистрации</exception>
        public static Exception RaiseTurnStarted(object ownerKey) =>
            RaiseTurn(ownerKey, _turnStarted, nameof(OnTurnStarted));

        /// <summary>
        /// Разослать конец хода; поднимает только владелец ключа. Первое исключение подписчика вызывающий передаёт в
        /// «Отказ» боя
        /// </summary>
        /// <param name="ownerKey">Ключ, выданный при регистрации обработчика</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        /// <exception cref="InvalidOperationException">Ключ не тот, что выдан при регистрации</exception>
        public static Exception RaiseTurnEnded(object ownerKey) =>
            RaiseTurn(ownerKey, _turnEnded, nameof(OnTurnEnded));

        /// <summary>
        /// Формула отсчёта хода из настроек боя; null — ассета нет или он недопустим (ошибки в лог). Читать внутри
        /// боя, не каждый кадр
        /// </summary>
        public static CountdownFormula CountdownFormula => Config?.CountdownFormula;

        /// <summary>
        /// Рассылка события хода по подписчику: каждое исключение подписчика — в лог целиком, первое — ответом
        /// </summary>
        /// <param name="ownerKey">Ключ вызывающего</param>
        /// <param name="subscribers">Подписчики на момент рассылки</param>
        /// <param name="eventName">Имя события — для сообщения в лог</param>
        private static Exception RaiseTurn(object ownerKey, Action subscribers, string eventName)
        {
            if (_turnOwnerKey == null || !ReferenceEquals(ownerKey, _turnOwnerKey))
                throw new InvalidOperationException(
                    $"{eventName}: событие хода поднимает только владелец ключа зарегистрированного обработчика.");
            if (subscribers == null)
                return null;

            Exception first = null;
            foreach (var subscriber in subscribers.GetInvocationList())
            {
                try
                {
                    ((Action)subscriber)();
                }
                catch (Exception exception)
                {
                    TurnError($"{eventName} subscriber failed: {exception}");
                    first ??= exception;
                }
            }

            return first;
        }

        private static void TurnError(string message) => Log.Print(LogLevel.Error, message, TurnFlowSource);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTurnFlowOnSessionStart()
        {
            _turnHandler = null;
            _turnOwnerKey = null;
            _turnStarted = null;
            _turnEnded = null;
        }

        /// <summary>Текущий ход «хода нет» — до регистрации обработчика ходов</summary>
        private sealed class NoTurn : ICurrentTurn
        {
            public TurnKey Key => null;

            public ExamplePawn Pawn => null;

            public int Side => -1;

            public TurnKind Kind => TurnKind.None;

            public bool IsEnding => false;
        }
    }
}
