using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Traits.Settings;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Предел шагов запуска в настройках черт вмещает самое длинное применение: иначе его оборвут посреди ударов, уже
    /// после оплаты.
    /// </summary>
    /// <remarks>0 — предела нет.</remarks>
    internal sealed class LaunchStepLimitCheck : IBattleCheckPart
    {
        private static readonly FindingCategory LowLimit = new("low-limit", "Мал предел шагов запуска",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { LowLimit };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (!run.TryLoadSettings<BattleSystemTraitsSettings>(BattleSystemTraitsSettings.ResourcePath,
                    out var asset))
                return;

            var limit = asset.MaxLaunchSteps;
            var isEnough = limit == 0 || limit >= AbilityLaunchPlan.MaxSteps;
            run.Add(BattleCheckRun.Locate(asset, nameof(asset.MaxLaunchSteps)), limit.ToString(),
                isEnough ? BattleCheckRun.Ok : LowLimit,
                isEnough
                    ? null
                    : $"предел {limit}, а у применения бывает до {AbilityLaunchPlan.MaxSteps} шагов: поставьте не " +
                      "меньше или 0 — без предела.");
        }
    }
}
