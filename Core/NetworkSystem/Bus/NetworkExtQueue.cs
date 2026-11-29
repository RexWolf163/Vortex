using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Очередь и слоты: выполняющихся запросов не больше лимита, остальные ждут в очереди в порядке постановки.
    /// </summary>
    /// <remarks>
    /// Слот запрос берёт сам, в своём ведении, тем же шагом, которым переходит в состояние «выполняется»:
    /// счётчик выполняющихся и состояния запросов не расходятся. Освободившийся слот заранее никому
    /// не раздаётся — его забирает первый готовый запрос очереди на своём кадре.
    /// </remarks>
    public partial class Network
    {
        /// <summary>Поставить запрос в конец очереди ожидающих слот.</summary>
        private static void EnterQueue(QueryRun run)
        {
            Registry.Enqueue(run.Query);
            run.InQueue = true;
        }

        /// <summary>Освободить слот запроса.</summary>
        private static void ReleaseSlot(QueryRun run)
        {
            if (!run.HoldsSlot)
                return;
            run.HoldsSlot = false;
            Registry.FreeSlot();
        }

        /// <summary>
        /// Дождаться слота для запроса, стоящего в очереди, и занять его. <c>false</c> — запрос завершён
        /// раньше (отмена, выход): ведение должно остановиться.
        /// </summary>
        private static async UniTask<bool> WaitSlot(QueryRun run)
        {
            while (true)
            {
                if (ShouldStop(run))
                    return false;
                if (TryTakeSlot(run))
                    return true;
                await UniTask.Yield();
            }
        }

        /// <summary>
        /// Занять слот, если он свободен и очередь дошла до запроса: впереди нет готовых к слоту запросов.
        /// Запрос, ещё не готовый к слоту (ждёт токен), стоит на своём месте и следующих не задерживает.
        /// Меняются только отметки: оповещений нет, состояние сменит ведение сразу после возврата.
        /// </summary>
        private static bool TryTakeSlot(QueryRun run)
        {
            if (Registry.RunningCount >= NetworkSettings.MaxConcurrent)
                return false;

            var queue = Registry.Queue;
            for (var index = 0; index < queue.Count; index++)
            {
                var candidate = Runs[queue[index]];
                if (!candidate.ReadyForSlot)
                    continue;
                if (!ReferenceEquals(candidate, run))
                    return false;

                Registry.Dequeue(run.Query);
                run.InQueue = false;
                Registry.TakeSlot();
                run.HoldsSlot = true;
                return true;
            }

            return false;
        }
    }
}
