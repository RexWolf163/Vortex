using System;
using System.Collections.Generic;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Завершение и освобождение запроса, запись наблюдаемых полей и оповещение потребителя.
    /// </summary>
    /// <remarks>
    /// Правило перехода: сначала записывается весь переход (данные исполнения, реестр, очередь, слот),
    /// потом рассылаются оповещения — подписчикам полей, обработчикам запроса, подписчикам реестра.
    /// Исключение у потребителя пишется в лог и переход не прерывает. Каждый переход и каждое оповещение
    /// идут под отметкой <see cref="BeginTransition"/> / <see cref="EndTransition"/>: выход из приложения,
    /// вызванный из оповещения, ждёт конца внешнего перехода.
    /// </remarks>
    public partial class Network
    {
        private static readonly KeyValuePair<string, string>[] NoHeaders = new KeyValuePair<string, string>[0];

        /// <summary>
        /// Пора ли ведению остановиться: запрос уже завершён, либо запрошена его отмена — тогда запрос
        /// завершается итогом <see cref="QueryOutcome.Cancelled"/>.
        /// </summary>
        private static bool ShouldStop(QueryRun run)
        {
            if (run.IsFinished)
                return true;
            if (!run.Cancellation.IsCancellationRequested)
                return false;
            Complete(run, QueryOutcome.Cancelled, null, "Запрос отменён.");
            return true;
        }

        /// <summary>
        /// Завершить запрос. Тихая часть: прервать и освободить попытку, убрать из очереди, вернуть слот,
        /// записать ответ. Оповещения: итог, обработчик итога, состояние «завершён», обработчик состояния;
        /// затем освобождение, если оно положено, и оповещение ожидающих. Для уже завершённого запроса
        /// ничего не делает.
        /// </summary>
        /// <param name="run">Данные исполнения запроса.</param>
        /// <param name="outcome">Итог запроса.</param>
        /// <param name="result">Результат последней попытки. <c>null</c> — ответа от транспорта нет.</param>
        /// <param name="message">Диагностическое сообщение.</param>
        private static void Complete(QueryRun run, QueryOutcome outcome, AttemptResult result, string message)
        {
            if (run.IsFinished)
                return;
            run.IsFinished = true;
            BeginTransition();
            try
            {
                WriteCompletion(run, outcome, result, message);
                NotifyCompletion(run, outcome);
            }
            finally
            {
                EndTransition();
            }
        }

        /// <summary>Тихая часть завершения: попытка, очередь, слот, время, отмена, ответ. Оповещений нет.</summary>
        private static void WriteCompletion(QueryRun run, QueryOutcome outcome, AttemptResult result, string message)
        {
            var query = run.Query;
            if (run.Attempt != null)
                AbortAttempt(run);
            if (run.InQueue)
            {
                Registry.Dequeue(query);
                run.InQueue = false;
            }

            if (run.HoldsSlot)
            {
                run.HoldsSlot = false;
                Registry.FreeSlot();
            }

            run.Total.Stop();
            run.Cancellation.Dispose();

            // Файл ответа лежит по пути приёмника только при успехе: его сохраняет попытка
            var savedToFile = outcome == QueryOutcome.Success && query.ResponseFilePath != null;
            query.Result = new Result(result?.StatusCode ?? 0,
                result != null ? result.Headers : NoHeaders,
                savedToFile ? null : result?.Bytes,
                savedToFile ? query.ResponseFilePath : null,
                (float)run.Total.Elapsed.TotalSeconds,
                query.Attempt,
                LogController.MaskValues(message, run.Secrets));
        }

        /// <summary>
        /// Оповещения о завершении. Пока они идут, данные исполнения на месте: «забрать» и «освободить»
        /// из оповещения только помечают запрос, освобождение — после рассылки.
        /// </summary>
        private static void NotifyCompletion(QueryRun run, QueryOutcome outcome)
        {
            var query = run.Query;
            SetOutcome(query, outcome);
            SetState(query, QueryState.Completed);
            LogFinish(run);
            if (query.AutoRelease || run.ReleaseRequested)
                Free(query);
            Runs.Remove(query);
            try
            {
                run.Completion?.TrySetResult(query);
            }
            catch (Exception exception)
            {
                LogSubscriberError(query, "ожидания завершения", exception);
            }
        }

        /// <summary>
        /// Прервать и освободить попытку: при завершении запроса и по таймауту. Исключение транспорта пишется
        /// в лог и ход не останавливает; освобождение выполняется, даже если прерывание бросило исключение.
        /// </summary>
        private static void AbortAttempt(QueryRun run)
        {
            var attempt = run.Attempt;
            run.Attempt = null;
            try
            {
                attempt.Abort();
            }
            catch (Exception exception)
            {
                LogTransportError(run, "прерывании", exception);
            }

            try
            {
                attempt.Dispose();
            }
            catch (Exception exception)
            {
                LogTransportError(run, "освобождении", exception);
            }
        }

        private static void LogTransportError(QueryRun run, string action, Exception exception) =>
            Log.Print(LogLevel.Error,
                $"Запрос №{run.Query.Id}: исключение транспорта при {action} попытки — " +
                LogController.MaskValues(exception.Message, run.Secrets), nameof(Network));

        /// <summary>
        /// Освободить завершённый запрос: исключить из реестра, состояние — «освобождён», событие «удалён».
        /// Выполняется один раз: для освобождённого запроса ничего не делает.
        /// </summary>
        private static void Free(Query query)
        {
            if (query.State.Value == QueryState.Released)
                return;
            BeginTransition();
            try
            {
                Registry.Remove(query);
                SetState(query, QueryState.Released);
                try
                {
                    Registry.CallOnRemoved(query);
                }
                catch (Exception exception)
                {
                    LogSubscriberError(query, "события «удалён»", exception);
                }
            }
            finally
            {
                EndTransition();
            }
        }

        /// <summary>Объявить, что запрос добавлен в реестр. Вызывается внутри перехода запуска.</summary>
        private static void RaiseAdded(Query query)
        {
            try
            {
                Registry.CallOnAdded(query);
            }
            catch (Exception exception)
            {
                LogSubscriberError(query, "события «добавлен»", exception);
            }
        }

        /// <summary>Сменить состояние запроса и сразу вызвать обработчик состояния.</summary>
        private static void SetState(Query query, QueryState state)
        {
            BeginTransition();
            try
            {
                var before = query.State.Value;
                try
                {
                    query.State.Set(state, Key);
                }
                catch (Exception exception)
                {
                    LogSubscriberError(query, "состояния", exception);
                }

                if (query.State.Value == before)
                    return;
                try
                {
                    query.CallStateHandler();
                }
                catch (Exception exception)
                {
                    LogSubscriberError(query, "состояния (обработчик)", exception);
                }
            }
            finally
            {
                EndTransition();
            }
        }

        /// <summary>
        /// Присвоить итог запроса и сразу вызвать обработчик итога. Вызывается только внутри перехода
        /// завершения.
        /// </summary>
        private static void SetOutcome(Query query, QueryOutcome outcome)
        {
            try
            {
                query.Outcome.Set(outcome, Key);
            }
            catch (Exception exception)
            {
                LogSubscriberError(query, "итога", exception);
            }

            try
            {
                query.CallOutcomeHandler();
            }
            catch (Exception exception)
            {
                LogSubscriberError(query, "итога (обработчик)", exception);
            }
        }

        /// <summary>
        /// Обновить прогресс отправки и скачивания. Обработчик прогресса вызывается только при изменении
        /// значения.
        /// </summary>
        private static void SetProgress(Query query, float upload, float download)
        {
            BeginTransition();
            try
            {
                var before = query.UploadProgress.Value;
                try
                {
                    query.UploadProgress.Set(upload, Key);
                }
                catch (Exception exception)
                {
                    LogSubscriberError(query, "прогресса отправки", exception);
                }

                if (query.UploadProgress.Value != before)
                    try
                    {
                        query.CallUploadProgressHandler();
                    }
                    catch (Exception exception)
                    {
                        LogSubscriberError(query, "прогресса отправки (обработчик)", exception);
                    }

                before = query.DownloadProgress.Value;
                try
                {
                    query.DownloadProgress.Set(download, Key);
                }
                catch (Exception exception)
                {
                    LogSubscriberError(query, "прогресса скачивания", exception);
                }

                if (query.DownloadProgress.Value != before)
                    try
                    {
                        query.CallDownloadProgressHandler();
                    }
                    catch (Exception exception)
                    {
                        LogSubscriberError(query, "прогресса скачивания (обработчик)", exception);
                    }
            }
            finally
            {
                EndTransition();
            }
        }
    }
}
