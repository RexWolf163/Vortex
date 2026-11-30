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
    /// Готовность сети: получение и проверка настроек связи после инициализации драйвера, выход из приложения.
    /// </summary>
    public partial class Network
    {
        /// <summary>Проверенные настройки связи. <c>null</c> — драйвер ещё не готов.</summary>
        private static INetworkSettings _settings;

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

        /// <summary>
        /// Драйвер готов: взять его настройки связи и проверить их. Нет настроек или в них ошибка — fast-fail.
        /// </summary>
        private static void OnDriverReady()
        {
            var settings = Driver.GetSettings();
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
        /// Самопроверка конфигурации связи в две волны — для проверок данных. Первая волна: ядро проверяет
        /// настройки, которые отдаёт драйвер, так же, как при подключении. Вторая — только если первая прошла:
        /// драйвер дополняет своими проверками (<see cref="INetworkDriver.SelfCheckConfiguration"/>).
        /// Если драйвер настроек не отдал (его инициализация не прошла), волна ядра пропускается, а волна
        /// драйвера запускается ради причины в логе. Состояние сети не меняется; ошибки пишутся в лог.
        /// </summary>
        /// <returns><c>null</c> — драйвер не подключён или конфигурация с ошибкой; иначе ответ драйвера.</returns>
        public static IReadOnlyList<string> SelfCheckConfiguration()
        {
            if (Driver == null)
            {
                Fail("Самопроверка: сетевой драйвер не подключён.");
                return null;
            }

            var settings = Driver.GetSettings();
            if (settings == null)
            {
                // Причину знает драйвер: его волна пишет её в лог. Нет и её — значит, драйвер не
                // инициализирован с нынешней конфигурацией.
                if (Driver.SelfCheckConfiguration() != null)
                    Fail("Самопроверка: драйвер не отдал настройки связи — его инициализация не прошла; " +
                         "после исправления нужна переинициализация (перекомпиляция скриптов).");
                return null;
            }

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
                LastTokens.Clear();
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
