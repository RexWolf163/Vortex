using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.CombatMath.Settings;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Элемент «Математика боя» есть в ассете настроек боя. Без него бой стартует, но первый расчёт даёт исключение;
    /// самопроверка этого не видит — проверять ей нечего.
    /// </summary>
    /// <remarks>Содержимое элемента не проверяет: это делает самопроверка ассета настроек боя.</remarks>
    internal sealed class CombatMathSettingsCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoElement = new("no-element", "Нет элемента «Математика боя»",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoElement };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (!run.TryLoadSettings<BattleSystemBattleSettings>(BattleSystemBattleSettings.ResourcePath,
                    out var asset))
                return;

            var found = CombatMathEditorSettings.Find();
            var isReady = found.State == CombatMathEditorSettings.SearchState.Ready;
            run.Add(BattleCheckRun.Locate(asset, string.Empty), nameof(CombatMathSettings),
                isReady ? BattleCheckRun.Ok : NoElement, found.Problem);
        }
    }
}
