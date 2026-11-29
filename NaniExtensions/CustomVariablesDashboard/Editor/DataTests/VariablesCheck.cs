using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Vortex.NaniExtensions.CustomVariablesDashboard.Editor.Model;
using Vortex.NaniExtensions.CustomVariablesDashboard.Editor.Sources;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.NaniExtensions.CustomVariablesDashboard.Editor.DataTests
{
    /// <summary>
    /// Переменные Naninovel в Data Tests: потеряшки (объявлена и не используется, используется и не объявлена,
    /// не пишется, не читается), двойники по регистру, исключения без переменной и проблемы сборки. Пересобирает
    /// карту окна <c>Custom Variables</c> (<see cref="VariableIndexBuilder"/>) и переносит его анализ
    /// (<see cref="LossAnalysis"/>) в отчёт; исключения окна продолжают действовать.
    /// </summary>
    /// <remarks>
    /// Каждая переменная без видимых потерь — находка «OK». Место находки — объявление в конфиге переменных или,
    /// если объявления нет, первое употребление (сценарий на строке или пресет квеста).
    /// </remarks>
    public sealed class VariablesCheck : IDataCheck
    {
        public const string CheckId = "nani-variables";

        private const string CategoryOk = "ok";
        private const string CategoryTwins = "case-twins";
        private const string CategoryStaleExclusion = "stale-exclusion";
        private const string CategoryProblem = "problem";

        private const string SettingsPath = "ProjectSettings/CustomVariablesDashboard.asset";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryId(LossKinds.DeclaredUnused), LossAnalysis.Title(LossKinds.DeclaredUnused), FindingSeverity.Warning),
            new(CategoryId(LossKinds.UsedUndeclared), LossAnalysis.Title(LossKinds.UsedUndeclared), FindingSeverity.Error),
            new(CategoryId(LossKinds.NeverWritten), LossAnalysis.Title(LossKinds.NeverWritten), FindingSeverity.Warning),
            new(CategoryId(LossKinds.NeverRead), LossAnalysis.Title(LossKinds.NeverRead), FindingSeverity.Warning),
            new(CategoryTwins, "Двойник по регистру", FindingSeverity.Error),
            new(CategoryStaleExclusion, "Исключение без переменной", FindingSeverity.Warning),
            new(CategoryProblem, "Проблема сборки", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Nani Variables";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            if (!VariableIndexBuilder.Rebuild())
                throw new OperationCanceledException();

            var index = VariableIndex.Current;
            var configPath = ConfigPath();
            var twins = LossAnalysis.GetCaseTwins(index).SelectMany(g => g.Select(e => (entry: e, group: g)))
                .ToDictionary(x => x.entry.Name, x => x.group, StringComparer.Ordinal);
            var findings = new List<CheckFinding>();

            foreach (var entry in index.Entries.Values.OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                var location = LocationOf(entry, configPath);
                var target = entry.Declaration != null ? $"= {entry.Declaration.InitialValue}" : $"связей: {entry.Links.Count}";
                var visible = LossAnalysis.GetVisible(entry);
                var issues = 0;

                foreach (var kind in LossAnalysis.Kinds)
                {
                    if ((visible & kind) == 0)
                        continue;
                    findings.Add(new CheckFinding(location, target, null, CategoryId(kind), Describe(entry, kind)));
                    issues++;
                }

                if (twins.TryGetValue(entry.Name, out var group))
                {
                    findings.Add(new CheckFinding(location, target, null, CategoryTwins,
                        $"имена отличаются только регистром: {string.Join(", ", group.Select(e => e.Name))}"));
                    issues++;
                }

                if (issues == 0)
                    findings.Add(new CheckFinding(location, target, null, CategoryOk,
                        $"связей: {entry.Links.Count}"));
            }

            foreach (var stale in LossAnalysis.GetStaleExclusions(index))
                findings.Add(new CheckFinding(
                    new FindingLocation(SettingsPath, 0, "Исключения", stale.variableName, stale.variableName),
                    stale.variableName, null, CategoryStaleExclusion, "переменной нет ни в конфиге, ни в употреблениях"));

            foreach (var problem in index.Problems)
                findings.Add(new CheckFinding(
                    new FindingLocation(string.IsNullOrEmpty(problem.AssetPath) ? SettingsPath : problem.AssetPath, 0,
                        problem.Source.ToString(), string.Empty, problem.Source.ToString(), problem.Line),
                    null, null, CategoryProblem, problem.Message));

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings,
                index.ScannedScripts + index.ScannedQuests, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Nani Variables", false, DataTestsMenu.ChecksPriority + 41)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<VariablesCheck>();

        private static string CategoryId(LossKinds kind) => kind switch
        {
            LossKinds.DeclaredUnused => "declared-unused",
            LossKinds.UsedUndeclared => "used-undeclared",
            LossKinds.NeverWritten => "never-written",
            LossKinds.NeverRead => "never-read",
            _ => kind.ToString()
        };

        /// <summary>Объявление — конфиг переменных; без объявления — первое употребление.</summary>
        private static FindingLocation LocationOf(VariableEntry entry, string configPath)
        {
            if (entry.Declaration != null || entry.Links.Count == 0)
                return new FindingLocation(configPath, 0, "CustomVariablesConfiguration", entry.Name, entry.Name);

            return entry.Links[0].Location switch
            {
                NaniLocation nani => new FindingLocation(nani.ScriptPath, 0, entry.Name, entry.Name, entry.Name, nani.Line),
                QuestLocation quest => new FindingLocation(
                    Fallback(AssetDatabase.GUIDToAssetPath(quest.PresetGuid), configPath), 0,
                    $"квест {quest.QuestName}", entry.Name, entry.Name),
                _ => new FindingLocation(configPath, 0, "CustomVariablesConfiguration", entry.Name, entry.Name)
            };
        }

        private static string Describe(VariableEntry entry, LossKinds kind)
        {
            var places = string.Join("; ", entry.Links.Take(3).Select(l => l.Location.Describe()));
            if (entry.Links.Count > 3)
                places += " …";
            return entry.Links.Count == 0 ? LossAnalysis.Title(kind) : $"{LossAnalysis.Title(kind)}; где: {places}";
        }

        private static string ConfigPath()
        {
            var guids = AssetDatabase.FindAssets("t:CustomVariablesConfiguration");
            return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : SettingsPath;
        }

        private static string Fallback(string path, string fallback) => string.IsNullOrEmpty(path) ? fallback : path;
    }
}
