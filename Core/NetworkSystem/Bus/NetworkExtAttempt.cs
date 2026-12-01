using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Ведение запроса: токен, слот, попытка, решение о повторе, завершение. Попытка опрашивается раз в кадр;
    /// время считается монотонно и не зависит от системных часов и масштаба игрового времени.
    /// </summary>
    /// <remarks>
    /// Ход запроса меняет только его ведение. После каждого оповещения потребителя (обработчик, подписчик)
    /// и после каждого ожидания ведение проверяет, не завершён ли запрос и не запрошена ли его отмена.
    /// </remarks>
    public partial class Network
    {
        /// <summary>
        /// Вести запрос от постановки в очередь до завершения. Первый шаг — со следующего кадра после запуска.
        /// Исключение внутри ведения — ошибка программиста: пишется в лог, запрос завершается итогом
        /// <see cref="QueryOutcome.Network"/> с пометкой о внутренней ошибке.
        /// </summary>
        private static async UniTaskVoid Execute(QueryRun run)
        {
            try
            {
                await UniTask.Yield();
                if (ShouldStop(run))
                    return;

                if (run.IsHostDisabled)
                {
                    Complete(run, QueryOutcome.HostDisabled, null,
                        $"Хост «{run.Query.Url.HostName}» выключен в активном окружении — запрос не отправлен.");
                    return;
                }

                if (!IsEnabled)
                {
                    Complete(run, QueryOutcome.NetworkDisabled, null, "Сеть выключена.");
                    return;
                }

                if (run.Body.MemorySize > NetworkSettings.MaxRequestBodySize)
                {
                    Complete(run, QueryOutcome.SizeExceeded, null, "Тело запроса больше лимита.");
                    return;
                }

                run.Total.Start();
                var needNewToken = false;
                AttemptResult rejected = null;
                while (true)
                {
                    // Токен — вне слота: запрос стоит в очереди и слот не получит, пока токена нет
                    if (run.AuthRule != null)
                    {
                        var (tokenStopped, timedOut, token) = await AcquireToken(run, needNewToken);
                        if (tokenStopped)
                            return;
                        // После 401 в ответе остаётся сам отказ сервера — и при таймауте, и при невыданном токене
                        if (timedOut)
                        {
                            Complete(run, QueryOutcome.Timeout, rejected,
                                "Источник токена не уложился в таймаут. Если источник сам отправляет запрос " +
                                "под этим же правилом авторизации, это цикл: адрес получения токена нужно " +
                                "вывести из-под правила.");
                            return;
                        }

                        if (string.IsNullOrEmpty(token))
                        {
                            Complete(run, QueryOutcome.ClientError, rejected, "Источник токена не выдал токен.");
                            return;
                        }

                        run.Token = token;
                        run.ReadyForSlot = true;
                    }

                    // После 401 запрос встаёт в конец очереди уже с новым токеном
                    if (!run.InQueue)
                        EnterQueue(run);
                    if (!await WaitSlot(run))
                        return;
                    // Слот занят этим же шагом: счётчик выполняющихся и состояние меняются вместе
                    SetState(run.Query, QueryState.Running);
                    if (ShouldStop(run))
                        return;

                    var (stopped, outcome, result, message) = await RunAttempt(run);
                    if (stopped)
                        return;
                    ReleaseSlot(run);
                    run.ReadyForSlot = run.AuthRule == null;

                    var pause = 0f;
                    // Ответ 401: один повтор с новым токеном, вне счёта политики и без паузы
                    if (result != null && result.StatusCode == 401 && run.AuthRule != null && !run.AuthRetried)
                    {
                        run.AuthRetried = true;
                        needNewToken = true;
                        rejected = result;
                    }
                    else
                    {
                        needNewToken = false;
                        // Отказ 401 относится только к обновлению токена сразу после него
                        rejected = null;
                        if (!TryGetRetryDelay(run, outcome, result, out pause))
                        {
                            Complete(run, outcome, result, message);
                            return;
                        }

                        run.Retries++;
                    }

                    SetState(run.Query, QueryState.WaitingRetry);
                    if (!await WaitPause(run, pause))
                        return;
                    // Слот получается заново, до него запрос остаётся в ожидании повтора. После паузы запрос
                    // встаёт в конец очереди сразу; после 401 — когда получит новый токен
                    if (!needNewToken)
                        EnterQueue(run);
                }
            }
            catch (Exception exception)
            {
                Log.Print(LogLevel.Error,
                    $"Запрос №{run.Query.Id}: исключение при ведении запроса — " +
                    LogController.MaskValues(exception.Message, run.Secrets) + "\n" + exception.StackTrace,
                    nameof(Network));
                Complete(run, QueryOutcome.Network, null, "Внутренняя ошибка: " + exception.Message);
            }
        }

        /// <summary>
        /// Одна попытка: заголовки, запуск в транспорте, покадровый опрос — прогресс, таймаут, отмена.
        /// Запрос к этому моменту держит слот, токен (если нужен) получен.
        /// </summary>
        /// <returns>
        /// <c>stopped</c> — запрос завершён внутри попытки (отмена, выход): ведение должно остановиться.
        /// Иначе — итог попытки, её результат (<c>null</c>, если транспорт не дал результата) и сообщение.
        /// </returns>
        private static async UniTask<(bool stopped, QueryOutcome outcome, AttemptResult result, string message)>
            RunAttempt(QueryRun run)
        {
            var query = run.Query;
            var settings = NetworkSettings;

            IReadOnlyList<KeyValuePair<string, string>> authHeaders = null;
            if (run.AuthRule != null)
            {
                authHeaders = run.AuthRule.Provider.GetHeaders(run.Token);
                HeaderController.Check(query.Id, authHeaders, Driver.ForbiddenHeaders, false);
            }

            var headers = HeaderController.Merge(settings.DefaultHeaders, query.Headers, run.Body.ContentType,
                authHeaders);
            // Заголовки авторизации несут токен: скрываются всегда, а не только по списку имён
            var maskedNames = LogController.JoinNames(settings.MaskedNames, authHeaders);
            run.Secrets = LogController.CollectSecrets(headers, run.Url.Url, maskedNames);

            SetProgress(query, 0f, 0f);
            if (ShouldStop(run))
                return (true, default, null, null);
            // Номер попытки растёт только у попытки, которая уходит в сеть
            query.Attempt++;
            LogAttempt(run, headers, maskedNames);

            var attempt = Driver.CreateAttempt(new PreparedAttempt(query.Id, query.Attempt, run.Url.Url,
                query.Method, headers, run.Body.Segments, query.ResponseFilePath, settings.MaxResponseSize,
                run.ForbidRedirects));
            run.Attempt = attempt;
            attempt.Run();

            var timer = Stopwatch.StartNew();
            while (true)
            {
                // Сначала ход запроса: после завершения (отмена, выход) попытка уже освобождена
                if (ShouldStop(run))
                    return (true, default, null, null);
                if (attempt.IsDone)
                    break;
                if (timer.Elapsed.TotalSeconds > run.Timeout)
                {
                    AbortAttempt(run);
                    return (false, QueryOutcome.Timeout, null, $"Попытка не уложилась в таймаут {run.Timeout} с.");
                }

                SetProgress(query, attempt.UploadProgress, attempt.DownloadProgress);
                // Обработчик прогресса мог прийтись на выход из приложения: попытки уже нет
                if (run.IsFinished)
                    return (true, default, null, null);
                await UniTask.Yield();
            }

            // Попытка завершена. Последнее оповещение о прогрессе — до сохранения файла ответа: отмена
            // из обработчика сильнее результата попытки, и файл потребителя при ней не перезаписывается
            var result = attempt.Result;
            SetProgress(query, attempt.UploadProgress, attempt.DownloadProgress);
            if (ShouldStop(run))
                return (true, default, null, null);

            // Дальше оповещений нет: файл сохраняется, попытка освобождается, итог уходит ведению
            var outcome = OutcomeController.FromResult(result);
            var message = result.Message;
            if (outcome == QueryOutcome.Success && query.ResponseFilePath != null
                                                && !attempt.SaveResponseFile(out var saveError))
            {
                // Сбой локальный: отдельная категория, политика повторов её не повторяет
                outcome = QueryOutcome.ResponseFileError;
                message = "Не удалось сохранить файл ответа: " + saveError;
            }

            DisposeAttempt(run);
            return (false, outcome, result, message);
        }

        /// <summary>Освободить ресурсы идущей попытки.</summary>
        private static void DisposeAttempt(QueryRun run)
        {
            run.Attempt.Dispose();
            run.Attempt = null;
        }
    }
}
