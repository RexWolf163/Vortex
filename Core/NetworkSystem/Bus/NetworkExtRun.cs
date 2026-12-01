using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>Данные исполнения запросов: по одной записи на запущенный и ещё не завершённый запрос.</summary>
    public partial class Network
    {
        /// <summary>
        /// Данные исполнения одного запроса от запуска до завершения: действующие значения, подготовленные
        /// части, текущая попытка, отмена, время, отметки хода. Параметры запроса остаются в <see cref="Query"/>.
        /// </summary>
        /// <remarks>
        /// Пишет в запись только ведение запроса. Операции потребителя над незавершённым запросом ход ведения
        /// не меняют: они оставляют запрос — отмену или пометку «освободить после завершения».
        /// </remarks>
        private sealed class QueryRun
        {
            /// <summary>Запрос, который исполняется.</summary>
            public readonly Query Query;

            /// <summary>Собранный адрес.</summary>
            public ResolvedUrl Url;

            /// <summary>Действующий таймаут попытки, секунды.</summary>
            public float Timeout;

            /// <summary>Действующее разрешение повторов.</summary>
            public bool AllowRetry;

            /// <summary>Действующая политика повторов.</summary>
            public RetryPolicy Policy;

            /// <summary>Подготовленное тело.</summary>
            public PreparedBody Body;

            /// <summary>Совпавшее правило авторизации. <c>null</c> — запрос без авторизации.</summary>
            public AuthRule AuthRule;

            /// <summary>Попытки идут с запретом переходов.</summary>
            public bool ForbidRedirects;

            /// <summary>Токен для ближайшей попытки. Имеет смысл только у запроса с авторизацией.</summary>
            public string Token;

            /// <summary>
            /// Запрос может занять слот: авторизация не нужна либо токен для попытки уже получен.
            /// Пока признака нет, запрос стоит в очереди на своём месте, слота не берёт и следующих
            /// не задерживает.
            /// </summary>
            public bool ReadyForSlot;

            /// <summary>Идущая попытка. <c>null</c> — попытки сейчас нет.</summary>
            public INetworkAttempt Attempt;

            /// <summary>
            /// Отмена запроса: связана с внешним токеном; её же запрашивает «освободить» у незавершённого
            /// запроса. Ведение видит отмену на ближайшем кадре.
            /// </summary>
            public CancellationTokenSource Cancellation;

            /// <summary>Общее время запроса с учётом повторов.</summary>
            public readonly Stopwatch Total = new();

            /// <summary>Повтор после ответа 401 уже был.</summary>
            public bool AuthRetried;

            /// <summary>Сколько повторов по политике уже сделано.</summary>
            public int Retries;

            /// <summary>Запрос стоит в очереди ожидающих слот.</summary>
            public bool InQueue;

            /// <summary>
            /// Запрос занимает слот лимита. Слот берётся тем же шагом, что и состояние «выполняется».
            /// </summary>
            public bool HoldsSlot;

            /// <summary>Хост выключен в активном окружении: запрос не отправляется.</summary>
            public bool IsHostDisabled;

            /// <summary>Запрос завершён: ведение должно остановиться.</summary>
            public bool IsFinished;

            /// <summary>Запрос просили освободить до завершения: освобождается сразу после завершения.</summary>
            public bool ReleaseRequested;

            /// <summary>
            /// Значения, которые нельзя показывать в сообщениях: маскируемые заголовки и параметры,
            /// от длинных к коротким.
            /// </summary>
            public IReadOnlyList<string> Secrets;

            /// <summary>Источник завершения для ожидающих. <c>null</c> — никто не ждёт.</summary>
            public UniTaskCompletionSource<Query> Completion;

            public QueryRun(Query query) => Query = query;
        }

        /// <summary>Данные исполнения запущенных и ещё не завершённых запросов.</summary>
        private static readonly Dictionary<Query, QueryRun> Runs = new();
    }
}
