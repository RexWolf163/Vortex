using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Traits.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>
    /// Предел шагов запуска в настройках черт вмещает самое длинное применение: иначе его оборвут посреди ударов, уже
    /// после оплаты.
    /// </summary>
    /// <remarks>0 — предела нет. Только читает.</remarks>
    public sealed class LaunchStepLimitCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-launch-step-limit";

        private const string CategoryOk = "ok";
        private const string CategoryLow = "low-limit";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            SettingsAssets.NoAsset,
            new(CategoryLow, "Мал предел шагов запуска", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Launch Step Limit";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var hasAsset = SettingsAssets.TryLoad<BattleSystemTraitsSettings>(findings,
                BattleSystemTraitsSettings.ResourcePath, out var asset);
            if (hasAsset)
            {
                var limit = asset.MaxLaunchSteps;
                var isEnough = limit == 0 || limit >= AbilityLaunchPlan.MaxSteps;
                findings.Add(new CheckFinding(SettingsAssets.Locate(asset, nameof(asset.MaxLaunchSteps)),
                    limit.ToString(), null, isEnough ? CategoryOk : CategoryLow,
                    isEnough
                        ? null
                        : $"предел {limit}, а у применения бывает до {AbilityLaunchPlan.MaxSteps} шагов: поставьте не " +
                          "меньше или 0 — без предела."));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, hasAsset ? 1 : 0, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Battle Launch Step Limit", false, DataTestsMenu.ChecksPriority + 67)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<LaunchStepLimitCheck>();
    }
}
