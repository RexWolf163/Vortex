using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>
    /// Счётчики действий за ход стоят в расширениях пешки настроек боя: без них бой уходит в «Отказ» на первом ходу.
    /// </summary>
    /// <remarks>Только читает.</remarks>
    public sealed class TurnActionCountersCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-turn-action-counters";

        private const string CategoryOk = "ok";
        private const string CategoryNoCounters = "no-turn-counters";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            SettingsAssets.NoAsset,
            new(CategoryNoCounters, "Нет счётчиков действий за ход", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Turn Action Counters";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var hasAsset = SettingsAssets.TryLoad<BattleSystemBattleSettings>(findings,
                BattleSystemBattleSettings.ResourcePath, out var asset);
            if (hasAsset)
            {
                var hasCounters = HasCounters(asset);
                findings.Add(new CheckFinding(SettingsAssets.Locate(asset, nameof(asset.PawnExtensions)),
                    nameof(TurnActionCounters), null, hasCounters ? CategoryOk : CategoryNoCounters,
                    hasCounters
                        ? null
                        : $"добавьте {nameof(TurnActionCounters)} в расширения пешки. Прежние сохранения с боем после " +
                          "этого не загрузятся."));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, hasAsset ? 1 : 0, 0);
        }

        private static bool HasCounters(BattleSystemBattleSettings asset)
        {
            foreach (var extension in asset.PawnExtensions)
                if (extension is TurnActionCounters)
                    return true;
            return false;
        }

        [MenuItem(DataTestsMenu.Root + "Battle Turn Action Counters", false, DataTestsMenu.ChecksPriority + 66)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<TurnActionCountersCheck>();
    }
}
