using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.Core.AppSystem.Bus;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Готовность сети: приём настроек связи по ссылке, проверка по сигналу готовности драйвера, выход
    /// из приложения.
    /// </summary>
    public partial class Network
    {
        /// <summary>Проверенные настройки связи. <c>null</c> — драйвер ещё не готов.</summary>
        private static INetworkSettings _settings;

        /// <summary>
        /// Ячейка «получено»: сюда драйвер записывает настройки по ссылке в своей инициализации. В работу
        /// (<see cref="_settings"/>) они переходят только после проверки по сигналу готовности драйвера.
        /// </summary>
        private static INetworkSettings _receivedSettings;

        /// <summary>Источник случайного разброса пауз повтора.</summary>
        private static readonly Random RandomSource = new();

        /// <summary>
        /// Отмена при выходе из приложения: её токен получают источники токена. После выхода заменяется
        /// новой — следующий запуск в том же домене начинает с неотменённой.
        /// </summary>
        private static CancellationTokenSource _exitCancellation = new();

        /// <summary>Идёт обработка выхода из приложения: запуск запросов в это время — fast-fail.</summary>
        private static bool _isExiting;

        /// <summary>
        /// Запросы, которые освободил выход из приложения, а не потребитель: каждый из них потребитель
        /// ещё может один раз забрать. Набор собирается заново при каждом выходе.
        /// </summary>
        private static readonly HashSet<Query> ExitReleased = new();

        /// <summary>Сколько переходов и оповещений сейчас на стеке вызовов.</summary>
        private static int _transitionDepth;

        /// <summary>Выход из приложения пришёл посреди перехода и ждёт его конца.</summary>
        private static bool _isExitPending;

        /// <summary>Ссылка, по которой драйвер записывает свои настройки (<see cref="INetworkDriver.SetSettingsLink"/>).</summary>
        private static void ReceiveSettings(INetworkSettings settings) => _receivedSettings = settings;

        /// <summary>
        /// Сигнал готовности драйвера: проверить полученные настройки и перевести их в работу. Обработчик
        /// подписан на событие драйвера раньше обработчика базы (<see cref="OnDriverConnect"/>), поэтому
        /// проверка проходит до <c>IsInit = true</c> и до очереди <c>Network.OnInit</c>. Нет настроек или в них
        /// ошибка — fast-fail: исключение обрывает рассылку события драйвера, база готовность не объявляет.
        /// </summary>
        private static void OnDriverReady()
        {
            Driver.OnInit -= OnDriverReady;
            var settings = _receivedSettings;
            _receivedSettings = null;
            if (settings == null)
                throw Fail("Сетевой драйвер не отдал настройки связи.");
            SettingsController.Validate(settings, Driver.ForbiddenHeaders);
            _settings = settings;

            if (settings.AuthRules.Count > 0 && !settings.FollowAuthRedirects && !Driver.CanForbidRedirects)
                Log.Print(LogLevel.Warning,
                    "Драйвер не умеет запрещать переходы — редиректы запросов с авторизацией выполнит транспорт.",
                    nameof(Network));

            App.OnExit -= OnAppExit;
            App.OnExit += OnAppExit;
        }

        /// <summary>
        /// Самопроверка конфигурации связи в две волны — для проверок данных. Драйвер подключён, но сеть не
        /// инициализирована — итог: ошибка подключения драйвера (причина записана в лог при подключении), волны
        /// не запускаются. Иначе первая волна: ядро проверяет настройки, которые отдаёт драйвер, так же, как
        /// при подключении. Вторая — только если первая прошла: драйвер дополняет своими проверками
        /// (<see cref="INetworkDriver.SelfCheckConfiguration"/>). Состояние сети не меняется; ошибки пишутся
        /// в лог.
        /// </summary>
        /// <returns><c>null</c> — драйвер не подключён, не инициализирован или конфигурация с ошибкой; иначе
        /// ответ драйвера.</returns>
        public static IReadOnlyList<string> SelfCheckConfiguration()
        {
            if (Driver == null)
            {
                Fail("Самопроверка: сетевой драйвер не подключён.");
                return null;
            }

            if (!IsInit)
            {
                Fail("Самопроверка: подключение сетевого драйвера не прошло — сеть не готова. Причина — в логе " +
                     "подключения; после исправления нужна переинициализация (перекомпиляция скриптов).");
                return null;
            }

            var settings = Driver.GetSettings();
            try
            {
                SettingsController.Validate(settings, Driver.ForbiddenHeaders);
            }
            catch (Exception)
            {
                // Проверка ядра уже записала ошибку в лог (fast-fail): здесь только итог самопроверки
                return null;
            }

            return Driver.SelfCheckConfiguration();
        }

        /// <summary>Начало перехода запроса или оповещения потребителя.</summary>
        private static void BeginTransition() => _transitionDepth++;

        /// <summary>
        /// Конец перехода или оповещения. Когда закончен внешний переход, выполняется выход из приложения,
        /// пришедший за это время.
        /// </summary>
        private static void EndTransition()
        {
            if (--_transitionDepth > 0 || !_isExitPending)
                return;
            _isExitPending = false;
            ExitAll();
        }

        /// <summary>
        /// Выход из приложения. Вызванный из оповещения потребителя, он откладывается до конца идущего
        /// перехода: запрос не освобождается посреди собственного перехода.
        /// </summary>
        private static void OnAppExit()
        {
            if (_isExiting)
                return;
            if (_transitionDepth > 0)
            {
                _isExitPending = true;
                return;
            }

            ExitAll();
        }

        /// <summary>
        /// Обработка выхода: источники токена получают отмену, незавершённые запросы отменяются,
        /// все запросы освобождаются, реестр очищается. Запрос, запущенный из оповещения за это время, —
        /// fast-fail: новых запросов не появляется. Запрос без автоосвобождения, который потребитель
        /// не успел забрать, запоминается: забрать его можно и после выхода, один раз.
        /// </summary>
        private static void ExitAll()
        {
            _isExiting = true;
            try
            {
                ExitReleased.Clear();
                var exit = _exitCancellation;
                _exitCancellation = new CancellationTokenSource();
                try
                {
                    exit.Cancel();
                }
                catch (Exception exception)
                {
                    Log.Print(LogLevel.Error,
                        $"Исключение у подписчика отмены при выходе — {exception.Message}\n{exception.StackTrace}",
                        nameof(Network));
                }

                exit.Dispose();
                TokenRequests.Clear();
                foreach (var run in new List<QueryRun>(Runs.Values))
                    Complete(run, QueryOutcome.Cancelled, null, "Выход из приложения.");
                foreach (var query in new List<Query>(Registry.Queries))
                {
                    if (!query.AutoRelease)
                        ExitReleased.Add(query);
                    Free(query);
                }

                Registry.Clear();
            }
            finally
            {
                _isExiting = false;
            }
        }
    }
}
