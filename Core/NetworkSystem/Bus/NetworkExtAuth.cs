using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Источники токена: код игры регистрирует под ключом асинхронную функцию выдачи токена. Ключ называет
    /// провайдер авторизации; к источнику обращается контроллер — перед каждой отправкой и после ответа 401.
    /// </summary>
    /// <remarks>
    /// Запрос ждёт токен вне слота лимита, поэтому источник может получать токен через <see cref="Network"/>.
    /// Одновременные обращения к одному источнику объединяются в один вызов.
    /// </remarks>
    public partial class Network
    {
        /// <summary>Одно обращение к источнику токена; его результат получают все запросы, которые его ждут.</summary>
        private sealed class TokenRequest
        {
            /// <summary>Обращение с признаком «нужен новый».</summary>
            public readonly bool NeedNew;

            /// <summary>
            /// Источник ответил или завершился ошибкой. Пишется после токена и может быть записан
            /// не с главного потока — если источник завершился там.
            /// </summary>
            public volatile bool IsDone;

            /// <summary>Выданный токен. Пусто — источник токен не выдал. Читается после <see cref="IsDone"/>.</summary>
            public string Token;

            public TokenRequest(bool needNew) => NeedNew = needNew;
        }

        /// <summary>Зарегистрированные источники токена по ключу.</summary>
        private static readonly Dictionary<string, Func<bool, CancellationToken, UniTask<string>>> TokenSources =
            new();

        /// <summary>
        /// Последние обращения к источникам токена по ключу. Словарь читается и пишется только с главного
        /// потока, писатель один — <see cref="RequestToken"/>; завершённое обращение остаётся записью до
        /// следующего и к нему уже не присоединяются. Вызовы источника по ключу идут строго по очереди,
        /// поэтому завершённое последнее обращение — последняя выдача токена этим источником.
        /// </summary>
        private static readonly Dictionary<string, TokenRequest> TokenRequests = new();

        /// <summary>
        /// Зарегистрировать источник токена под ключом. Повторная регистрация ключа заменяет прежний источник,
        /// в лог пишется предупреждение.
        /// </summary>
        /// <param name="key">Ключ источника: тот же, что называет провайдер авторизации.</param>
        /// <param name="source">
        /// Функция выдачи токена. Первый аргумент — признак «нужен новый»: <c>true</c> после ответа 401.
        /// Второй — токен отмены: срабатывает при выходе из приложения; отмена отдельного запроса вызов
        /// не прерывает — его результат могут ждать другие запросы. Пустой результат — токен получить
        /// не удалось. Запрос ждёт токен не дольше своего таймаута попытки.
        /// </param>
        public static void RegisterTokenSource(string key, Func<bool, CancellationToken, UniTask<string>> source)
        {
            if (TokenSources.ContainsKey(key))
                Log.Print(LogLevel.Warning,
                    $"Источник токена «{key}» зарегистрирован повторно — прежний заменён.", nameof(Network));
            TokenSources[key] = source;
        }

        /// <summary>
        /// Дождаться токена для ближайшей попытки запроса. Слот запрос в это время не занимает.
        /// </summary>
        /// <param name="run">Данные исполнения запроса.</param>
        /// <param name="afterReject">Предыдущая попытка получила ответ 401.</param>
        /// <returns>
        /// <c>stopped</c> — запрос завершён раньше (отмена, выход): ведение должно остановиться.
        /// <c>timedOut</c> — источник не уложился в таймаут попытки. Иначе — токен; пусто, если источник его
        /// не выдал.
        /// </returns>
        private static async UniTask<(bool stopped, bool timedOut, string token)> AcquireToken(QueryRun run,
            bool afterReject)
        {
            var key = run.AuthRule.Provider.TokenSourceKey;
            // Таймаут один на всё ожидание токена, сколько бы обращений оно ни заняло
            var timer = Stopwatch.StartNew();
            while (true)
            {
                // Отменённый запрос к источнику не обращается
                if (ShouldStop(run))
                    return (true, false, null);

                // Отклонён старый токен, а источник с тех пор уже выдал другой — новый просить незачем.
                // Последняя выдача — токен последнего завершённого обращения по ключу
                var isRefreshed = TokenRequests.TryGetValue(key, out var last) && last.IsDone
                                  && !string.IsNullOrEmpty(last.Token) && last.Token != run.Token;
                var needNew = afterReject && !isRefreshed;
                var request = RequestToken(key, needNew);
                while (!request.IsDone)
                {
                    if (ShouldStop(run))
                        return (true, false, null);
                    if (timer.Elapsed.TotalSeconds > run.Timeout)
                        return (false, true, null);
                    await UniTask.Yield();
                }

                if (ShouldStop(run))
                    return (true, false, null);
                if (string.IsNullOrEmpty(request.Token))
                    return (false, false, request.Token);

                // Запросу нужен был новый токен, а присоединиться пришлось к обращению без признака,
                // и оно вернуло тот же отклонённый токен. Оно завершено — следующее обращение создаст
                // сам запрос, уже с признаком: вызовы источника идут по очереди, не параллельно
                if (needNew && !request.NeedNew && request.Token == run.Token)
                    continue;
                return (false, false, request.Token);
            }
        }

        /// <summary>
        /// Обращение к источнику токена. К идущему обращению запрос присоединяется всегда, каким бы оно
        /// ни было: второго вызова источника, пока идёт первый, нет. Завершённое обращение заменяется новым.
        /// </summary>
        private static TokenRequest RequestToken(string key, bool needNew)
        {
            if (TokenRequests.TryGetValue(key, out var current) && !current.IsDone)
                return current;

            var request = new TokenRequest(needNew);
            TokenRequests[key] = request;
            CallTokenSource(key, request).Forget();
            return request;
        }

        /// <summary>
        /// Вызвать источник токена и записать результат обращения. Исключение источника пишется в лог:
        /// токен считается невыданным. Продолжение может выполниться не на главном потоке, поэтому общих
        /// словарей оно не касается — только кладёт результат в обращение.
        /// </summary>
        private static async UniTaskVoid CallTokenSource(string key, TokenRequest request)
        {
            var exit = _exitCancellation.Token;
            try
            {
                request.Token = await TokenSources[key](request.NeedNew, exit);
            }
            catch (OperationCanceledException) when (exit.IsCancellationRequested)
            {
                // Выход из приложения: запросы уже завершены
            }
            catch (Exception exception)
            {
                Log.Print(LogLevel.Error,
                    $"Источник токена «{key}» завершился исключением — {exception.Message}\n{exception.StackTrace}",
                    nameof(Network));
            }

            request.IsDone = true;
        }
    }
}
