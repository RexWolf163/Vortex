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
#if ENABLE_ADDRESSABLES
using Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor;
#endif

namespace Vortex.Unity.DataTestsSystem.Checks.Database
{
    /// <summary>
    /// GUID пресетов базы данных (<see cref="IRecordPreset.GuidPreset"/>): не пустой и уникальный. При активном
    /// Addressables-драйвере базы — ещё и правило пресета базы (<see cref="DatabasePresetAddressables"/>): своя запись в
    /// Addressables (не через папку), ровно одна метка базы, группа базы из <c>DatabaseSettings</c> (если задана).
    /// </summary>
    /// <remarks>
    /// GUID задаётся инициализатором поля, поэтому копия ассета получает тот же GUID. При загрузке базы
    /// дубль даёт рассогласование: в реестре записей остаётся первый пресет, в индексе пресетов — последний.
    /// Проверяются все ассеты-пресеты проекта (кроме исключённых папок), не только загружаемые драйвером: пресет,
    /// который драйвер не загрузит, — тоже находка. OK — пресет без единой находки.
    ///
    /// Нарушения правила (кроме «Через папку») исправляются тем же, что пункт «Mark as DatabasePreset»: пресет
    /// приводится к правилу целиком (<see cref="DatabasePresetAddressables.MarkAsDatabasePresets"/>). «Через папку» не
    /// исправляется: папку надо убрать из Addressables вручную — в ней может быть не только база.
    /// </remarks>
    public sealed class GuidPresetsCheck : IFixableCheck
    {
        public const string CheckId = "database-guids";

        private const string CategoryOk = "ok";
        private const string CategoryDuplicate = "duplicate-guid";
        private const string CategoryEmpty = "empty-guid";
        private const string CategoryNotAddressable = "not-addressable";
        private const string CategoryNoLabel = "no-database-label";
        private const string CategoryViaFolder = "via-folder";
        private const string CategorySeveralLabels = "several-database-labels";
        private const string CategoryWrongGroup = "wrong-group";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryDuplicate, "Дубль GUID", FindingSeverity.Error),
            new(CategoryEmpty, "Пустой GUID", FindingSeverity.Error),
            new(CategoryNotAddressable, "Не Addressable", FindingSeverity.Error),
            new(CategoryViaFolder, "Через папку", FindingSeverity.Error),
            new(CategoryNoLabel, "Нет метки базы", FindingSeverity.Error),
            new(CategorySeveralLabels, "Несколько меток базы", FindingSeverity.Error),
            new(CategoryWrongGroup, "Не в группе базы", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Database GUIDs";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var presets = CollectPresets(settings, progress);
            var byGuid = presets.Where(p => !string.IsNullOrEmpty(p.guid))
                .GroupBy(p => p.guid, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(p => p.path).ToList(), StringComparer.Ordinal);

#if ENABLE_ADDRESSABLES
            var addressables = DatabasePresetAddressables.IsDriverActive;
            var labels = addressables ? DatabasePresetAddressables.Labels : null;
            var groupGuid = addressables ? DatabasePresetAddressables.GroupGuid : null;
#endif

            var findings = new List<CheckFinding>();
            foreach (var (path, typeName, name, guid) in presets)
            {
                var before = findings.Count;
                var owner = $"{typeName} «{name}»";
                var location = new FindingLocation(path, 0, owner, "guid", typeName);
                if (string.IsNullOrEmpty(guid))
                    findings.Add(new CheckFinding(location, guid, null, CategoryEmpty,
                        "GUID пустой — запись не найти по GUID; сгенерировать кнопкой в инспекторе пресета"));
                else if (byGuid[guid].Count > 1)
                {
                    var others = byGuid[guid].Where(p => p != path).ToList();
                    findings.Add(new CheckFinding(location, guid, others[0], CategoryDuplicate,
                        $"тот же GUID у {others.Count} пресет(ов): {string.Join(", ", others.Take(5))}" +
                        $"{(others.Count > 5 ? ", …" : string.Empty)} — у копии сгенерировать новый GUID"));
                }

#if ENABLE_ADDRESSABLES
                if (addressables)
                    AddAddressablesFinding(findings, new FindingLocation(path, 0, owner, "Addressables", typeName),
                        labels, groupGuid);
#endif

                if (findings.Count == before)
                    findings.Add(new CheckFinding(location, guid, null, CategoryOk));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, presets.Count, 0);
        }

#if ENABLE_ADDRESSABLES
        /// <summary>
        /// Находка, если пресет нарушает правило пресета базы (<see cref="DatabasePresetAddressables.GetState"/>)
        /// </summary>
        private static void AddAddressablesFinding(List<CheckFinding> findings, FindingLocation location,
            string[] labels, string groupGuid)
        {
            var expected = labels.Length > 0
                ? string.Join(", ", labels)
                : "метки базы не заданы в DatabaseSettings";
            const string fix = "; пункт «Mark as DatabasePreset» в контекстном меню ассета";
            switch (DatabasePresetAddressables.GetState(location.AssetPath, labels, groupGuid))
            {
                case PresetAddressablesState.NotAddressable:
                    findings.Add(new CheckFinding(location, expected, null, CategoryNotAddressable,
                        "пресет не Addressable — Addressables-драйвер базы его не загрузит" + fix));
                    break;
                case PresetAddressablesState.ViaFolder:
                    findings.Add(new CheckFinding(location, expected, null, CategoryViaFolder,
                        "пресет Addressable только через запись папки — папки в Addressables не встраиваются: " +
                        "убрать папку из Addressables, затем пометить пресет" + fix));
                    break;
                case PresetAddressablesState.NoDatabaseLabel:
                    findings.Add(new CheckFinding(location, expected, null, CategoryNoLabel,
                        "пресет Addressable, но без метки базы — драйвер грузит только по меткам " +
                        "DatabaseSettings" + fix));
                    break;
                case PresetAddressablesState.SeveralDatabaseLabels:
                    findings.Add(new CheckFinding(location, expected, null, CategorySeveralLabels,
                        "на записи пресета больше одной метки базы — драйвер загрузит его по разу на каждую" + fix));
                    break;
                case PresetAddressablesState.WrongGroup:
                    findings.Add(new CheckFinding(location, expected, null, CategoryWrongGroup,
                        "запись пресета не в группе базы из DatabaseSettings" + fix));
                    break;
            }
        }
#endif

#if ENABLE_ADDRESSABLES
        public bool CanFix(string categoryId) =>
            categoryId is CategoryNotAddressable or CategoryNoLabel or CategorySeveralLabels or CategoryWrongGroup;

        public string DescribeFix(string categoryId) =>
            "Для каждого пресета из находок — то же, что пункт «Mark as DatabasePreset»: пресет приводится к правилу " +
            "пресета базы. Нет записи в Addressables — создаётся в группе базы из DatabaseSettings (не задана — в группе " +
            "по умолчанию); на записи остаётся ровно одна метка базы (первая по порядку DatabaseSettings из стоящих, нет " +
            "ни одной — первая метка базы); запись переносится в группу базы, если она задана." +
            "\n\nПропускаются пресеты с подтверждёнными отклонениями этой категории.";

        public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress)
        {
            if (!CanFix(categoryId))
                throw new InvalidOperationException($"Категория «{categoryId}» не исправляется.");
            if (!DatabasePresetAddressables.IsDriverActive)
                return "Addressables-драйвер базы не активен — ничего не помечено";

            // Подтверждённое отклонение защищает весь файл: пометка Addressable — на уровне ассета
            var protectedPaths = new HashSet<string>(ignored.Select(f => f.Location.AssetPath), StringComparer.Ordinal);
            var paths = new SortedSet<string>(findings.Select(f => f.Location.AssetPath), StringComparer.Ordinal);
            var skipped = paths.Where(protectedPaths.Contains).ToList();
            paths.ExceptWith(skipped);

            if (progress.Report($"Пометка пресетов: {paths.Count}", 0f))
                throw new OperationCanceledException();

            for (var i = 0; i < skipped.Count; i++)
                skipped[i] += " — есть подтверждённые отклонения";

            int marked;
            try
            {
                marked = DatabasePresetAddressables.MarkAsDatabasePresets(paths, skipped);
            }
            catch (InvalidOperationException e)
            {
                return $"ничего не помечено: {e.Message}";
            }

            var summary = $"пресетов помечено {marked}";
            if (skipped.Count > 0)
                summary += $"; пропущено {skipped.Count}:\n" + string.Join("\n", skipped);
            return summary;
        }
#else
        public bool CanFix(string categoryId) => false;

        public string DescribeFix(string categoryId) => string.Empty;

        public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress) =>
            throw new InvalidOperationException("Без ENABLE_ADDRESSABLES проверка ничего не исправляет.");
#endif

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
