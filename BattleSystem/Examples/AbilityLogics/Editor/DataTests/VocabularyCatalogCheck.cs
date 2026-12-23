using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>
    /// Виды обращения и метки журнала из словаря образцов есть в каталогах основы: без записи вид или метку нельзя
    /// выбрать в пресете логики.
    /// </summary>
    /// <remarks>В бою каталоги не читаются. Новый ключ словаря попадает в проверку сам. Только читает.</remarks>
    public sealed class VocabularyCatalogCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-vocabulary-catalog";

        private const string CategoryOk = "ok";
        private const string CategoryNoKey = "no-catalog-key";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            SettingsAssets.NoAsset,
            new(CategoryNoKey, "Ключа нет в каталоге основы", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Vocabulary Catalog";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var hasAsset = SettingsAssets.TryLoad<BattleSystemImpactRulesSettings>(findings,
                BattleSystemImpactRulesSettings.ResourcePath, out var asset);
            if (hasAsset)
            {
                var kinds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in asset.CallKindCatalog)
                    kinds.Add(entry.Key);
                CheckKeys(findings, asset, nameof(asset.CallKindCatalog), typeof(ExampleCallKinds), kinds);

                var tags = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in asset.JournalTagCatalog)
                    tags.Add(entry.Key);
                CheckKeys(findings, asset, nameof(asset.JournalTagCatalog), typeof(ExampleJournalTags), tags);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, hasAsset ? 1 : 0, 0);
        }

        /// <summary>По находке на каждую строковую константу словаря</summary>
        private static void CheckKeys(List<CheckFinding> findings, BattleSystemImpactRulesSettings asset,
            string catalog, Type vocabulary, HashSet<string> known)
        {
            foreach (var field in vocabulary.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!field.IsLiteral || field.GetRawConstantValue() is not string key)
                    continue;
                var isKnown = known.Contains(key);
                findings.Add(new CheckFinding(SettingsAssets.Locate(asset, $"{catalog}[{key}]"), key, null,
                    isKnown ? CategoryOk : CategoryNoKey,
                    isKnown ? null : $"{vocabulary.Name}.{field.Name}: добавьте ключ «{key}» в каталог."));
            }
        }

        [MenuItem(DataTestsMenu.Root + "Battle Vocabulary Catalog", false, DataTestsMenu.ChecksPriority + 65)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<VocabularyCatalogCheck>();
    }
}
