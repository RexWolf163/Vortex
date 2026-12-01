using System;
using System.Collections.Generic;
using System.Globalization;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.SettingsSystem.Bus;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Логи сети. Подробные логи хода запроса пишутся при включённом переключателе в отладочных настройках;
    /// ошибки и предупреждения — всегда. Неуспешный итог запроса пишется предупреждением и без подробных
    /// логов. Значения из списка скрываемых имён заменяются, тела обрезаются.
    /// </summary>
    /// <remarks>Сбой записи лога ход запроса не прерывает: он сам пишется в лог ошибкой.</remarks>
    public partial class Network
    {
        /// <summary>Подробные логи включены.</summary>
        private static bool IsVerbose => Settings.Data()?.NetworkDebugMode ?? false;

        /// <summary>Подробный лог: запрос запущен.</summary>
        private static void LogLaunch(QueryRun run)
        {
            try
            {
                if (!IsVerbose)
                    return;
                var settings = NetworkSettings;
                var body = LogController.DescribeBody(run.Body.Segments, run.Body.IsForm, settings.MaskedNames,
                    settings.LogBodyLength);
                Print($"№{run.Query.Id} {Address(run)} — запущен" +
                      (string.IsNullOrEmpty(body) ? string.Empty : "\nтело: " + body));
            }
            catch (Exception exception)
            {
                LogWriteError(run.Query, exception);
            }
        }

        /// <summary>Подробный лог: попытка отправляется.</summary>
        /// <param name="run">Данные исполнения запроса.</param>
        /// <param name="headers">Заголовки попытки.</param>
        /// <param name="maskedNames">Имена, значения которых скрываются: список настроек и заголовки авторизации.</param>
        private static void LogAttempt(QueryRun run, IReadOnlyDictionary<string, string> headers,
            IReadOnlyList<string> maskedNames)
        {
            try
            {
                if (!IsVerbose)
                    return;
                Print($"№{run.Query.Id} попытка {run.Query.Attempt}; заголовки: " +
                      LogController.MaskHeaders(headers, maskedNames));
            }
            catch (Exception exception)
            {
                LogWriteError(run.Query, exception);
            }
        }

        /// <summary>
        /// Запрос завершён. Неуспешный итог — предупреждение, пишется всегда; исключения — отмена, выключенная
        /// сеть и выключенный хост. Остальное — подробный лог. Тело ответа — только в подробном логе.
        /// </summary>
        private static void LogFinish(QueryRun run)
        {
            try
            {
                var query = run.Query;
                var outcome = query.Outcome.Value;
                var isFailure = outcome != QueryOutcome.Success && outcome != QueryOutcome.NotModified
                                                                && outcome != QueryOutcome.Cancelled
                                                                && outcome != QueryOutcome.NetworkDisabled
                                                                && outcome != QueryOutcome.HostDisabled;
                var isVerbose = IsVerbose;
                if (!isFailure && !isVerbose)
                    return;

                var result = query.Result;
                var text = $"№{query.Id} {Address(run)} — завершён: {outcome}, код {result.StatusCode}, " +
                           $"попыток {result.Attempts}, {result.Duration.ToString("0.###", CultureInfo.InvariantCulture)} с";
                if (outcome == QueryOutcome.Network && !Driver.IsNetworkReachable)
                    text += "; по данным драйвера сеть недоступна";
                if (!string.IsNullOrEmpty(result.Message))
                    text += "\nсообщение: " + result.Message;
                if (isVerbose)
                {
                    var body = LogController.DescribeBody(result.Bytes, result.FilePath,
                        NetworkSettings.LogBodyLength);
                    if (!string.IsNullOrEmpty(body))
                        text += "\nтело ответа: " + body;
                }

                if (isFailure)
                    Log.Print(LogLevel.Warning, "[Network] " + text, nameof(Network));
                else
                    Print(text);
            }
            catch (Exception exception)
            {
                LogWriteError(run.Query, exception);
            }
        }

        /// <summary>
        /// Ошибка в коде потребителя: исключение обработчика запроса или подписчика. Пока запрос ведётся,
        /// его скрываемые значения в сообщении заменяются.
        /// </summary>
        private static void LogSubscriberError(Query query, string source, Exception exception)
        {
            var message = Runs.TryGetValue(query, out var run)
                ? LogController.MaskValues(exception.Message, run.Secrets)
                : exception.Message;
            Log.Print(LogLevel.Error,
                $"Запрос №{query.Id}: исключение у подписчика {source} — {message}\n{exception.StackTrace}",
                nameof(Network));
        }

        /// <summary>Метод и адрес запроса для лога: значения скрываемых параметров заменены.</summary>
        private static string Address(QueryRun run) =>
            $"{run.Query.Method} {LogController.MaskUrl(run.Url.Url, NetworkSettings.MaskedNames)}";

        private static void LogWriteError(Query query, Exception exception) =>
            Log.Print(LogLevel.Error,
                $"Запрос №{query.Id}: не удалось записать лог — {exception.Message}\n{exception.StackTrace}",
                nameof(Network));

        private static void Print(string text) =>
            Log.Print(new LogData(LogLevel.Common, "[Network] " + text, nameof(Network)));
    }
}
