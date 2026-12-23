using System;
using System.Collections.Generic;
using System.Reflection;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Виды обращения и метки журнала из словаря образцов есть в каталогах основы: без записи вид или метку нельзя
    /// выбрать в пресете логики.
    /// </summary>
    /// <remarks>В бою каталоги не читаются. Новый ключ словаря попадает в проверку сам.</remarks>
    internal sealed class VocabularyCatalogCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoKey = new("no-catalog-key", "Ключа нет в каталоге основы",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoKey };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (!run.TryLoadSettings<BattleSystemImpactRulesSettings>(BattleSystemImpactRulesSettings.ResourcePath,
                    out var asset))
                return;

            var kinds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in asset.CallKindCatalog)
                kinds.Add(entry.Key);
            CheckKeys(run, asset, nameof(asset.CallKindCatalog), typeof(ExampleCallKinds), kinds);

            var tags = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in asset.JournalTagCatalog)
                tags.Add(entry.Key);
            CheckKeys(run, asset, nameof(asset.JournalTagCatalog), typeof(ExampleJournalTags), tags);
        }

        /// <summary>По находке на каждую строковую константу словаря</summary>
        private static void CheckKeys(BattleCheckRun run, BattleSystemImpactRulesSettings asset, string catalog,
            Type vocabulary, HashSet<string> known)
        {
            foreach (var field in vocabulary.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!field.IsLiteral || field.GetRawConstantValue() is not string key)
                    continue;
                var isKnown = known.Contains(key);
                run.Add(BattleCheckRun.Locate(asset, $"{catalog}[{key}]"), key, isKnown ? BattleCheckRun.Ok : NoKey,
                    isKnown ? null : $"{vocabulary.Name}.{field.Name}: добавьте ключ «{key}» в каталог.");
            }
        }
    }
}
