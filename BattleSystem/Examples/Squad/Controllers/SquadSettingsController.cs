using System;
using Vortex.BattleSystem.Examples.Squad.Abstractions;
using Vortex.BattleSystem.Examples.Squad.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.Examples.Squad.Controllers
{
    /// <summary>Доступ к формуле опыта из ассета настроек в игре.</summary>
    internal static class SquadSettingsController
    {
        /// <summary>Формула опыта</summary>
        /// <exception cref="InvalidOperationException">Нет ассета настроек, их несколько или в нём нет формулы</exception>
        internal static ExperienceFormula GetFormula()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemSquadSettings>(out var problem);
            if (settings == null)
                throw new InvalidOperationException(problem);
            return settings.ExperienceFormula ?? throw new InvalidOperationException(
                "В настройках отряда нет формулы опыта: слот пуст или тип формулы не найден.");
        }
    }
}
