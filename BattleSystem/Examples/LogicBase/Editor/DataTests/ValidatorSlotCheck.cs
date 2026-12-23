using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.LogicBase.Editor.DataTests
{
    /// <summary>
    /// Слот валидатора настроек основы: в нём стоит валидатор Logic base. Пустой слот выключает правило лимита ресурса
    /// молча — ошибка; другой валидатор — предупреждение (замена — право проекта, но правило Logic base тогда не
    /// действует); нет ассета настроек основы — ошибка.
    /// </summary>
    /// <remarks>
    /// Читает ассет основы через её открытый контракт (путь ассета и свойство слота); ассет не меняет.
    /// </remarks>
    public sealed class ValidatorSlotCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-logicbase-validator-slot";

        private const string ValidatorField = "validator";
        private const string CategoryOk = "ok";
        private const string CategoryEmpty = "empty-slot";
        private const string CategoryOther = "other-validator";
        private const string CategoryNoAsset = "no-settings-asset";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryEmpty, "Слот валидатора пуст", FindingSeverity.Error),
            new(CategoryOther, "В слоте другой валидатор", FindingSeverity.Warning),
            new(CategoryNoAsset, "Нет ассета настроек основы", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Validator Slot";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var path = $"Resources/{BattleSystemImpactRulesSettings.ResourcePath}";
            var expected = nameof(ResourceLimitValidator);
            var asset = Resources.Load<BattleSystemImpactRulesSettings>(BattleSystemImpactRulesSettings.ResourcePath);
            if (asset == null)
            {
                findings.Add(new CheckFinding(new FindingLocation(path, 0, path, ValidatorField), expected, null,
                    CategoryNoAsset, "ассет настроек основы не найден — слот валидатора не проверить"));
                return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, 0, 0);
            }

            var assetPath = AssetDatabase.GetAssetPath(asset);
            var location = new FindingLocation(assetPath, 0, nameof(BattleSystemImpactRulesSettings), ValidatorField);
            var validator = asset.Validator;
            if (validator == null)
                findings.Add(new CheckFinding(location, expected, null, CategoryEmpty,
                    $"слот пуст — правило лимита ресурса не действует; поставить {expected} с приоритетом 0"));
            else if (validator is ResourceLimitValidator)
                findings.Add(new CheckFinding(location, expected, null, CategoryOk));
            else
                findings.Add(new CheckFinding(location, expected, null, CategoryOther,
                    $"в слоте {validator.GetType().Name} — правило лимита ресурса Logic base не действует"));

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, 1, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Battle Validator Slot", false, DataTestsMenu.ChecksPriority + 61)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<ValidatorSlotCheck>();
    }
}
