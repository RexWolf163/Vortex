using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Vortex.Unity.DatabaseSystem.Presets;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.Unity.DataTestsSystem.Checks.Database
{
    /// <summary>
    /// GUID пресетов базы данных (<see cref="IRecordPreset.GuidPreset"/>): не пустой и уникальный.
    /// </summary>
    /// <remarks>
    /// GUID задаётся инициализатором поля, поэтому копия ассета получает тот же GUID. При загрузке базы
    /// дубль даёт рассогласование: в реестре записей остаётся первый пресет, в индексе пресетов — последний.
    /// Проверяются все ассеты-пресеты проекта (кроме исключённых папок), не только загружаемые драйвером.
    /// </remarks>
    public sealed class GuidPresetsCheck : IDataCheck
    {
        public const string CheckId = "database-guids";

        private const string CategoryOk = "ok";
        private const string CategoryDuplicate = "duplicate-guid";
        private const string CategoryEmpty = "empty-guid";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryDuplicate, "Дубль GUID", FindingSeverity.Error),
            new(CategoryEmpty, "Пустой GUID", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Database GUIDs";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var presets = CollectPresets(settings, progress);
            var byGuid = presets.Where(p => !string.IsNullOrEmpty(p.guid))
                .GroupBy(p => p.guid, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(p => p.path).ToList(), StringComparer.Ordinal);

            var findings = new List<CheckFinding>();
            foreach (var (path, typeName, name, guid) in presets)
            {
                var location = new FindingLocation(path, 0, $"{typeName} «{name}»", "guid", typeName);
                if (string.IsNullOrEmpty(guid))
                {
                    findings.Add(new CheckFinding(location, guid, null, CategoryEmpty,
                        "GUID пустой — запись не найти по GUID; сгенерировать кнопкой в инспекторе пресета"));
                    continue;
                }

                var owners = byGuid[guid];
                if (owners.Count == 1)
                {
                    findings.Add(new CheckFinding(location, guid, null, CategoryOk));
                    continue;
                }

                var others = owners.Where(p => p != path).ToList();
                findings.Add(new CheckFinding(location, guid, others[0], CategoryDuplicate,
                    $"тот же GUID у {others.Count} пресет(ов): {string.Join(", ", others.Take(5))}" +
                    $"{(others.Count > 5 ? ", …" : string.Empty)} — у копии сгенерировать новый GUID"));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, presets.Count, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Database GUIDs", false, DataTestsMenu.ChecksPriority + 30)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<GuidPresetsCheck>();

        /// <summary>Все ассеты-реализации <see cref="IRecordPreset"/>: путь, тип, имя, GUID.</summary>
        private static List<(string path, string typeName, string name, string guid)> CollectPresets(
            DataTestsSettings settings, ICheckProgress progress)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var type in TypeCache.GetTypesDerivedFrom<IRecordPreset>())
            {
                if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters ||
                    !typeof(UnityEngine.ScriptableObject).IsAssignableFrom(type))
                    continue;
                foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!ProjectFiles.IsExcluded(path, settings))
                        paths.Add(path);
                }
            }

            var result = new List<(string, string, string, string)>();
            var index = 0;
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)index++ / paths.Count))
                    throw new OperationCanceledException();
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is IRecordPreset preset)
                        result.Add((path, asset.GetType().Name, asset.name, preset.GuidPreset));
            }

            return result;
        }
    }
}
