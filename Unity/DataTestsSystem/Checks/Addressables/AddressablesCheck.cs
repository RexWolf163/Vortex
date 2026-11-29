using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.Unity.DataTestsSystem.Checks.Addressables
{
    /// <summary>
    /// Проверка ссылок <c>AssetReference</c> в префабах, ассетах и сценах: на что ссылаются и помечена ли цель
    /// как Addressable в группе, которая попадает в билд.
    /// </summary>
    /// <remarks>
    /// Ссылки ищутся разбором YAML (<see cref="YamlAssetReferenceScanner"/>), объекты не загружаются.
    /// Адрессабельность — через <see cref="AddressableAssetSettings.FindAssetEntry(string, bool)"/> с учётом
    /// неявных записей (ассет внутри папки-адрессабла). Файлы в бинарной сериализации — вне модели проверки:
    /// считаются пропущенными.
    /// </remarks>
    public sealed class AddressablesCheck : IDataCheck
    {
        public const string CheckId = "addressables";

        private const string CategoryOk = "ok";
        private const string CategoryNotAddressable = "not-addressable";
        private const string CategoryNotInBuild = "not-in-build";
        private const string CategoryMissing = "missing";
        private const string CategoryEmpty = "empty";
        private const string CategoryUnparsed = "unparsed";

        private static readonly string[] Extensions = { ".prefab", ".asset", ".unity" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNotAddressable, "Не адрессабл", FindingSeverity.Error),
            new(CategoryNotInBuild, "Группа не в билде", FindingSeverity.Error),
            new(CategoryMissing, "Потерян", FindingSeverity.Error),
            new(CategoryEmpty, "Пустая ссылка", FindingSeverity.Warning),
            new(CategoryUnparsed, "Не разобрано", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Addressables";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables == null)
                throw new InvalidOperationException(
                    "[DataTests] Addressable Asset Settings не созданы: Window → Asset Management → Addressables → Groups.");

            var files = ProjectFiles.Collect(Extensions, settings);
            var verdicts = new Dictionary<string, Verdict>();
            var scriptNames = new Dictionary<string, string>();
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;

            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, (float)i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(path);
                if (!YamlAssetReferenceScanner.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                foreach (var occurrence in YamlAssetReferenceScanner.Scan(path, text, scriptNames))
                    findings.Add(ToFinding(occurrence, addressables, verdicts));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        private static CheckFinding ToFinding(AssetReferenceOccurrence occurrence, AddressableAssetSettings addressables,
            Dictionary<string, Verdict> verdicts)
        {
            var location = new FindingLocation(occurrence.AssetPath, occurrence.LocalFileId, occurrence.OwnerLabel,
                occurrence.PropertyPath, occurrence.OwnerKey);

            if (occurrence.Malformed)
                return new CheckFinding(location, occurrence.Guid, null, CategoryUnparsed, occurrence.Note);

            if (!verdicts.TryGetValue(occurrence.Guid, out var verdict))
            {
                verdict = Classify(occurrence.Guid, addressables);
                verdicts[occurrence.Guid] = verdict;
            }

            var details = string.IsNullOrEmpty(occurrence.Note)
                ? verdict.Details
                : string.IsNullOrEmpty(verdict.Details) ? occurrence.Note : $"{verdict.Details}; {occurrence.Note}";
            return new CheckFinding(location, occurrence.Guid, verdict.TargetPath, verdict.CategoryId, details);
        }

        private static Verdict Classify(string guid, AddressableAssetSettings addressables)
        {
            if (string.IsNullOrEmpty(guid))
                return new Verdict(CategoryEmpty, null, null);

            var targetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(targetPath) || (!File.Exists(targetPath) && !Directory.Exists(targetPath)))
                return new Verdict(CategoryMissing, null, "GUID не найден в проекте");

            var entry = addressables.FindAssetEntry(guid, true);
            if (entry == null)
                return new Verdict(CategoryNotAddressable, targetPath, null);

            var group = entry.parentGroup;
            var schema = group != null ? group.GetSchema<BundledAssetGroupSchema>() : null;
            if (schema == null)
                return new Verdict(CategoryNotInBuild, targetPath,
                    $"группа «{group?.Name ?? "?"}» без BundledAssetGroupSchema");
            if (!schema.IncludeInBuild)
                return new Verdict(CategoryNotInBuild, targetPath, $"группа «{group.Name}»: Include In Build выключен");

            return new Verdict(CategoryOk, targetPath, $"группа «{group.Name}»");
        }

        [MenuItem(DataTestsMenu.Root + "Addressables", false, DataTestsMenu.ChecksPriority)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<AddressablesCheck>();

        private sealed class Verdict
        {
            public string CategoryId { get; }
            public string TargetPath { get; }
            public string Details { get; }

            public Verdict(string categoryId, string targetPath, string details)
            {
                CategoryId = categoryId;
                TargetPath = targetPath;
                Details = details;
            }
        }
    }
}
