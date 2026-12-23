using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Bus;

namespace Vortex.Sdk.UIs.SaveLoad
{
    /// <summary>
    /// Чтение сводок всех сейвов порциями по кадрам: сотни сейвов не дают рывка.
    /// </summary>
    internal static class SaveSummaryReader
    {
        /// <summary>Сколько секунд кадра занимает чтение; одна сводка читается и сверх этого</summary>
        private const double FrameBudget = 0.004;

        /// <summary>
        /// Сводки всех читаемых сейвов. Сейв, удалённый во время чтения, в результат не попадает. Уложилось в долю
        /// одного кадра — завершается сразу, без ожидания.
        /// </summary>
        public static async UniTask<Dictionary<string, SaveSummary>> ReadAll(CancellationToken token)
        {
            var summaries = new Dictionary<string, SaveSummary>();
            var deadline = Time.realtimeSinceStartupAsDouble + FrameBudget;
            foreach (var guid in SaveController.GetIndex(true).Keys)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    await UniTask.Yield(token);
                    deadline = Time.realtimeSinceStartupAsDouble + FrameBudget;
                }

                if (SaveController.TryGetSummary(guid, out var summary))
                    summaries[guid] = summary;
            }

            var actual = SaveController.GetIndex(true);
            foreach (var guid in summaries.Keys.Where(guid => !actual.ContainsKey(guid)).ToArray())
                summaries.Remove(guid);
            return summaries;
        }
    }
}
