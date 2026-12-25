using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Выбор игрока: способность, для которой указывают цели, и уже выбранные пешки. Пишет только контроллер выбора
    /// </summary>
    internal sealed class PlayerChoice
    {
        /// <param name="forecast">Предрасчёт выбранной способности: из него берутся допустимые цели</param>
        internal PlayerChoice(AbilityForecast forecast) => Forecast = forecast;

        /// <summary>Предрасчёт выбранной способности</summary>
        internal AbilityForecast Forecast { get; }

        /// <summary>Выбранные цели: выбор из предрасчёта → пешка, по одной на сторону боя</summary>
        internal Dictionary<TargetSelection, ExamplePawn> Selected { get; } = new();
    }
}
