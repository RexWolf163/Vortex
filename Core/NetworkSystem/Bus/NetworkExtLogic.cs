using System;
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Контракт обращений к логике контроллера сети. Через эти операции с логикой работают точка входа
    /// и операции над запросом. Все операции — только с главного потока.
    /// </summary>
    public partial class Network
    {
        /// <summary>
        /// Настройки связи, полученные от драйвера и проверенные. Гейт работы сети: пока система не
        /// инициализирована (<c>IsInit == false</c>) — fast-fail, через него проходят все обращения к настройкам.
        /// </summary>
        internal static INetworkSettings NetworkSettings =>
            IsInit ? _settings : throw Fail("Сеть не готова: драйвер не подключён или его инициализация не прошла.");

        /// <summary>
        /// Запустить запрос: проверки при запуске, реестр, очередь. Допустимо только для запроса в состоянии
        /// <see cref="QueryState.Building"/>: повторный запуск — fast-fail. Слот, попытка и итог — со следующего
        /// кадра: внутри вызова запуска запрос не завершается.
        /// </summary>
        internal static void Launch(Query query)
        {
            if (query.State.Value != QueryState.Building)
                throw Fail(query, $"повторный запуск (состояние {query.State.Value}). Для повтора нужен новый запрос.");
            if (!HasDriver())
                throw Fail(query, "сетевой драйвер не подключён.");
            if (_isExiting)
                throw Fail(query, "запуск во время выхода из приложения.");

            // Проверки запуска и подготовка: любая ошибка — исключение, запрос остаётся несобранным
            var run = PrepareRun(query, NetworkSettings);

            // Переход записывается целиком и ведение стартует до оповещений: обработчик хода не меняет
            Runs.Add(query, run);
            Registry.Add(query);
            EnterQueue(run);
            Execute(run).Forget();

            BeginTransition();
            try
            {
                SetState(query, QueryState.Queued);
                RaiseAdded(query);
                LogLaunch(run);
            }
            finally
            {
                EndTransition();
            }
        }

        /// <summary>
        /// Дождаться завершения запущенного запроса. По исходу запроса исключений не бросает: отмена, таймаут
        /// и ошибки — это итог запроса. Для незапущенного запроса — fast-fail; для уже завершённого или
        /// освобождённого — готово сразу.
        /// </summary>
        internal static UniTask<Query> WaitAsync(Query query)
        {
            var state = query.State.Value;
            if (state == QueryState.Building)
                throw Fail(query, "ожидание до запуска.");
            if (state == QueryState.Completed || state == QueryState.Released)
                return UniTask.FromResult(query);

            var run = Runs[query];
            run.Completion ??= new UniTaskCompletionSource<Query>();
            return run.Completion.Task;
        }

        /// <summary>
        /// Забрать запрос с присвоенным итогом: отдать его и исключить из реестра; запрос переходит
        /// в состояние <see cref="QueryState.Released"/>. Вызванная из оповещения о завершении, операция
        /// возвращает запрос сразу, а освобождение наступает после рассылки. До итога, повторно, после
        /// «освободить» и для запроса с автоосвобождением — fast-fail. Запрос, который освободил выход
        /// из приложения раньше, чем его забрали, отдаётся один раз без ошибки.
        /// </summary>
        internal static Query Take(Query query)
        {
            if (query.AutoRelease)
                throw Fail(query, "GetResult у запроса с автоосвобождением: он покидает реестр сам.");
            // Освободил выход, а не потребитель: правило «один раз» потребитель не нарушал
            if (ExitReleased.Remove(query))
                return query;
            if (query.Outcome.Value == QueryOutcome.None || query.State.Value == QueryState.Released)
                throw Fail(query, $"GetResult в состоянии {query.State.Value}: результат забирают один раз, " +
                                  "после присвоения итога.");

            // Данные исполнения есть, пока идёт рассылка завершения: освободит само завершение
            if (!Runs.TryGetValue(query, out var run))
            {
                Free(query);
                return query;
            }

            if (run.ReleaseRequested)
                throw Fail(query, "GetResult повторно или после «освободить»: результат забирают один раз.");
            run.ReleaseRequested = true;
            return query;
        }

        /// <summary>
        /// Освободить запрос. Завершённый освобождается сразу; из оповещения о завершении — после рассылки.
        /// Для незавершённого это запрос на отмену: ведение завершит его итогом
        /// <see cref="QueryOutcome.Cancelled"/> и освободит на ближайшем кадре, не внутри вызова.
        /// Для уже освобождённого запроса ничего не делает; для незапущенного — fast-fail.
        /// </summary>
        internal static void Release(Query query)
        {
            switch (query.State.Value)
            {
                case QueryState.Building:
                    throw Fail(query, "«освободить» до запуска.");
                case QueryState.Released:
                    return;
            }

            // Данных исполнения нет — запрос завершён и рассылка завершения закончена
            if (!Runs.TryGetValue(query, out var run))
            {
                Free(query);
                return;
            }

            run.ReleaseRequested = true;
            // Запрос, который уже завершается, освободит само завершение
            if (!run.IsFinished)
                run.Cancellation.Cancel();
        }

        /// <summary>
        /// Прочитать тело ответа запроса в объект класса <typeparamref name="T"/>. Пока у запроса нет
        /// результата и для запроса с файлом-приёмником — fast-fail. Работает и после того, как запрос забрали
        /// или освободили. Исход чтения — в результате, не исключением.
        /// </summary>
        internal static ReadResult<T> Read<T>(Query query)
        {
            if (query.Result == null)
                throw Fail(query, $"чтение тела в состоянии {query.State.Value}: тело читается после завершения.");
            if (query.ResponseFilePath != null)
                throw Fail(query, "чтение тела в объект у запроса с файлом-приёмником: файл читает потребитель.");

            var bytes = query.Result.Bytes;
            if (bytes == null || bytes.Length == 0)
                return ReadResult<T>.NoData();

            var settings = NetworkSettings;
            var address = UrlBuildController.Compose(query, settings);
            var maskInput = UrlBuildController.Resolve(address, address, query.Id).MaskInput;
            return RuleController.FindBodyProvider(settings, maskInput).Deserialize<T>(bytes);
        }

        /// <summary>
        /// Драйвер подключён: сеть не готова до проверки настроек нового подключения; подписка на сигнал
        /// готовности драйвера; ссылка на ячейку настроек (по образцу индекса базы данных).
        /// </summary>
        /// <remarks>
        /// База вызывает этот метод до своей подписки на <c>OnInit</c> драйвера
        /// (<c>SystemController.SetDriver</c>), поэтому <see cref="OnDriverReady"/> срабатывает раньше её
        /// обработчика: настройки проверены до <c>IsInit = true</c>.
        /// </remarks>
        protected override void OnDriverConnect()
        {
            _settings = null;
            _receivedSettings = null;
            Driver.OnInit -= OnDriverReady;
            Driver.OnInit += OnDriverReady;
            Driver.SetSettingsLink(ReceiveSettings);
        }

        /// <summary>
        /// Драйвер отключается — это происходит только при замене драйвера, а смены драйвера в рантайме нет:
        /// fast-fail. Прежний драйвер и его настройки остаются в силе.
        /// </summary>
        protected override void OnDriverDisconnect()
        {
            // База сбросила признак готовности до вызова: возвращаем его, замена не состоится
            IsInit = _settings != null;
            throw Fail("Повторное назначение сетевого драйвера: смены драйвера в рантайме нет.");
        }

        private static Exception Fail(string message) =>
            NetworkTools.Fail(new InvalidOperationException(message), nameof(Network));

        private static Exception Fail(Query query, string message) =>
            NetworkTools.Fail(new InvalidOperationException($"Запрос №{query.Id}: {message}"), nameof(Network));
    }
}
