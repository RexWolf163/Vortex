using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.CombatMath.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.CombatMath.Editor.DataTests
{
    /// <summary>
    /// Элемент «Математика боя» есть в ассете настроек боя. Без него бой стартует, но первый расчёт даёт исключение;
    /// самопроверка этого не видит — проверять ей нечего.
    /// </summary>
    /// <remarks>
    /// Содержимое элемента не проверяет: это делает самопроверка ассета настроек боя. Только читает.
    /// </remarks>
    public sealed class CombatMathSettingsCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-combatmath-settings";

        private const string CategoryOk = "ok";
        private const string CategoryNoAsset = "no-settings-asset";
        private const string CategoryNoElement = "no-element";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNoAsset, "Нет ассета настроек боя", FindingSeverity.Error),
            new(CategoryNoElement, "Нет элемента «Математика боя»", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Combat Math Settings";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var found = CombatMathEditorSettings.Find();
            var hasAsset = found.State != CombatMathEditorSettings.SearchState.NoAsset;
            var path = hasAsset
                ? AssetDatabase.GetAssetPath(found.Asset)
                : $"Resources/{BattleSystemBattleSettings.ResourcePath}";
            var location = new FindingLocation(path, 0, nameof(BattleSystemBattleSettings), string.Empty);
            var findings = new List<CheckFinding>
            {
                new(location, nameof(CombatMathSettings), null, Categorize(found.State), found.Problem)
            };
            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, hasAsset ? 1 : 0, 0);
        }

        /// <summary>Категория отчёта по итогу поиска элемента</summary>
        private static string Categorize(CombatMathEditorSettings.SearchState state) => state switch
        {
            CombatMathEditorSettings.SearchState.Ready => CategoryOk,
            CombatMathEditorSettings.SearchState.NoElement => CategoryNoElement,
            _ => CategoryNoAsset
        };

        [MenuItem(DataTestsMenu.Root + "Battle Combat Math Settings", false, DataTestsMenu.ChecksPriority + 62)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<CombatMathSettingsCheck>();
    }
}
