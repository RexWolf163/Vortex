using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Сторож простоя: пока бой не выключен и не в «Отказе», копит время живых кадров, в которых ImpactWave занят;
    /// простой обнуляет счёт. Счёт больше T — «Отказ» с источником «сторож».
    /// </summary>
    /// <remarks>
    /// Время кадра берётся без масштаба времени и с отсечкой предельным шагом кадра: пока приложение свёрнуто или
    /// стоит на точке останова, кадров нет — счёт не растёт. Простой отмечается и по оповещению ImpactWave: корень,
    /// поставленный из оповещения о простое, оставляет ImpactWave занятым на границах кадров. Одна петля за раз —
    /// своя отмена при каждом запуске и остановке.
    /// </remarks>
    internal static class BattleWatchdog
    {
        private static CancellationTokenSource _cancellation;
        private static float _busySeconds;

        /// <summary>Запустить сторожа заново</summary>
        /// <param name="limitSeconds">Время T, с</param>
        internal static void Start(float limitSeconds)
        {
            Stop();
            _busySeconds = 0f;
            _cancellation = new CancellationTokenSource();
            RunAsync(limitSeconds, _cancellation.Token).Forget();
        }

        /// <summary>Остановить сторожа</summary>
        internal static void Stop()
        {
            if (_cancellation == null)
                return;

            _cancellation.Cancel();
            _cancellation.Dispose();
            _cancellation = null;
        }

        /// <summary>Отметить простой ImpactWave — счёт обнуляется</summary>
        internal static void NoteIdle() => _busySeconds = 0f;

        private static async UniTaskVoid RunAsync(float limitSeconds, CancellationToken token)
        {
            try
            {
                while (!await UniTask.NextFrame(token).SuppressCancellationThrow())
                {
                    if (!ImpactWaveBus.IsBusy)
                    {
                        _busySeconds = 0f;
                        continue;
                    }

                    _busySeconds += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
                    if (_busySeconds <= limitSeconds)
                        continue;

                    BattleFaultController.Fail(BattleFailureSource.Watchdog,
                        $"ImpactWave занят без простоя дольше {limitSeconds} с", null);
                    return;
                }
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException, "сторож простоя прерван исключением",
                    exception);
            }
        }
    }
}
