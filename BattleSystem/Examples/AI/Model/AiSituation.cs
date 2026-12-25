using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Обстановка для одного решения ИИ: ходящая пешка, предрасчёты её способностей, свои и враги, проба по запросу.
    /// </summary>
    public sealed class AiSituation
    {
        private readonly Func<AbilityForecast, IReadOnlyList<ExamplePawn>, UniTask<AbilityTrial>> _runTrial;

        /// <summary>Обстановка</summary>
        /// <param name="pawn">Ходящая пешка</param>
        /// <param name="forecasts">Предрасчёты её способностей</param>
        /// <param name="allies">Её сторона</param>
        /// <param name="enemies">Другая сторона</param>
        /// <param name="runTrial">Как поставить пробу</param>
        internal AiSituation(ExamplePawn pawn, IReadOnlyList<AbilityForecast> forecasts,
            IReadOnlyList<ExamplePawn> allies, IReadOnlyList<ExamplePawn> enemies,
            Func<AbilityForecast, IReadOnlyList<ExamplePawn>, UniTask<AbilityTrial>> runTrial)
        {
            Pawn = pawn;
            Forecasts = forecasts;
            Allies = allies;
            Enemies = enemies;
            _runTrial = runTrial;
        }

        /// <summary>Ходящая пешка</summary>
        public ExamplePawn Pawn { get; }

        /// <summary>Предрасчёты способностей ходящей в порядке её черт</summary>
        public IReadOnlyList<AbilityForecast> Forecasts { get; }

        /// <summary>Свои вместе с ходящей, в порядке состава: и павшие, но без изгнанных</summary>
        public IReadOnlyList<ExamplePawn> Allies { get; }

        /// <summary>Враги в порядке состава: и павшие, но без изгнанных</summary>
        public IReadOnlyList<ExamplePawn> Enemies { get; }

        /// <summary>Проба: что получится, если применить способность к этим целям</summary>
        /// <param name="forecast">Предрасчёт способности с ответом «можно»</param>
        /// <param name="targets">По одной цели на каждый вид, который выбирают; выбирать нечего — пустой список</param>
        /// <returns>Итог; ответ при этих целях бывает и «нельзя»</returns>
        /// <exception cref="OperationCanceledException">Ход сорван: решение больше не нужно</exception>
        public UniTask<AbilityTrial> RunTrial(AbilityForecast forecast, IReadOnlyList<ExamplePawn> targets) =>
            _runTrial(forecast, targets);
    }
}
