using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AI.Controllers
{
    /// <summary>
    /// Проба для ИИ: поднимает признак превью, ждёт итог и опускает признак. Каждая проба — под своим подъёмом, поэтому
    /// варианты считаются от настоящих значений.
    /// </summary>
    internal static class AiTrialController
    {
        /// <summary>Дождаться кадра, на котором ImpactWave свободен, а признак превью опущен; не меньше одного кадра</summary>
        /// <param name="token">Срыв шага</param>
        /// <exception cref="OperationCanceledException">Шаг сорван</exception>
        internal static async UniTask WaitReady(CancellationToken token)
        {
            do
                await UniTask.NextFrame(token);
            while (ImpactWaveBus.IsBusy || ImpactWaveBus.IsPreview);
        }

        /// <summary>Поставить пробу и дождаться итога; признак превью к возврату опущен</summary>
        /// <param name="forecast">Предрасчёт способности с ответом «можно»</param>
        /// <param name="targets">Выбранные цели</param>
        /// <param name="token">Срыв шага</param>
        /// <exception cref="OperationCanceledException">Шаг сорван или предрасчёт устарел: будет новый</exception>
        /// <exception cref="InvalidOperationException">Признак превью опустил кто-то другой</exception>
        internal static async UniTask<AbilityTrial> Run(AbilityForecast forecast, IReadOnlyList<ExamplePawn> targets,
            CancellationToken token)
        {
            await WaitReady(token);
            if (!forecast.IsActual)
                throw new OperationCanceledException($"{forecast.Ability}: предрасчёт устарел посреди решения ИИ.");

            BattleBus.SetPreview(true);
            var isRaised = true;
            try
            {
                var answer = new UniTaskCompletionSource<AbilityTrial>();
                AbilityLogicsBus.RunTrial(forecast.Ability, targets, result => answer.TrySetResult(result));
                var (isCanceled, trial) =
                    await answer.Task.AttachExternalCancellation(token).SuppressCancellationThrow();
                if (!isCanceled && trial != null)
                    return trial;

                // Пробу отменяет только опускание признака: дальше он уже не наш
                isRaised = isCanceled;
                // Срыв приходит из рассылки боя, отмена — из опускания признака: переключать его оттуда нельзя
                await UniTask.NextFrame();
                token.ThrowIfCancellationRequested();
                throw new InvalidOperationException(
                    $"{forecast.Ability}: пробу ИИ отменили — признак превью опустил кто-то другой.");
            }
            finally
            {
                // Сбой ImpactWave снимает признак вместе с выключением боя
                if (isRaised && ImpactWaveBus.IsPreview && !ImpactWaveBus.IsFaulted)
                    BattleBus.SetPreview(false);
            }
        }
    }
}
