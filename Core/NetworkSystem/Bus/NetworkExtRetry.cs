using System;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>Повторы: решение о повторе после попытки и пауза перед ним.</summary>
    public partial class Network
    {
        /// <summary>
        /// Нужен ли повтор и какая перед ним пауза. Повтор выполняется, если повторы разрешены, итог входит
        /// в список повторяемых и попытки не исчерпаны. <c>Retry-After</c> не больше максимальной паузы
        /// задаёт паузу; больше — повторы прекращаются.
        /// </summary>
        private static bool TryGetRetryDelay(QueryRun run, QueryOutcome outcome, AttemptResult result,
            out float delay)
        {
            delay = 0f;
            var policy = run.Policy;
            // Первая попытка входит в максимум: сделано попыток по политике — повторы плюс одна
            if (!run.AllowRetry || run.Retries + 1 >= policy.MaxAttempts)
                return false;
            if (!RetryController.IsRetryable(policy, outcome, result?.StatusCode ?? 0))
                return false;

            delay = RetryController.GetDelay(policy, run.Retries + 1, RandomSource);
            if (!policy.RespectRetryAfter || result == null
                                          || !RetryController.TryGetRetryAfter(result.Headers, DateTime.UtcNow,
                                              out var retryAfter))
                return true;
            if (retryAfter > policy.MaxDelay)
                return false;

            delay = retryAfter;
            return true;
        }

        /// <summary>
        /// Выждать паузу перед повтором; слот в это время свободен. <c>false</c> — запрос завершён раньше
        /// (отмена, выход): ведение должно остановиться. Проверка выполняется и при нулевой паузе.
        /// </summary>
        private static async UniTask<bool> WaitPause(QueryRun run, float seconds)
        {
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < seconds)
            {
                if (ShouldStop(run))
                    return false;
                await UniTask.Yield();
            }

            return !ShouldStop(run);
        }
    }
}
