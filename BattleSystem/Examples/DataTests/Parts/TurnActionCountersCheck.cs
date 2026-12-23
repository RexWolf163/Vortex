using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Счётчики действий за ход стоят в расширениях пешки настроек боя: без них бой уходит в «Отказ» на первом ходу.
    /// </summary>
    internal sealed class TurnActionCountersCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoCounters = new("no-turn-counters", "Нет счётчиков действий за ход",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoCounters };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (!run.TryLoadSettings<BattleSystemBattleSettings>(BattleSystemBattleSettings.ResourcePath,
                    out var asset))
                return;

            var hasCounters = HasCounters(asset);
            run.Add(BattleCheckRun.Locate(asset, nameof(asset.PawnExtensions)), nameof(TurnActionCounters),
                hasCounters ? BattleCheckRun.Ok : NoCounters,
                hasCounters
                    ? null
                    : $"добавьте {nameof(TurnActionCounters)} в расширения пешки. Прежние сохранения с боем после " +
                      "этого не загрузятся.");
        }

        private static bool HasCounters(BattleSystemBattleSettings asset)
        {
            foreach (var extension in asset.PawnExtensions)
                if (extension is TurnActionCounters)
                    return true;
            return false;
        }
    }
}
