using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.Unity.DataTestsSystem.Checks.Addressables
{
    /// <summary>
    /// Проверка групп Addressables: пустые группы (без единой записи) и ссылки настроек на группы,
    /// ассет которых удалён.
    /// </summary>
    /// <remarks>
    /// Группы берутся из <see cref="AddressableAssetSettings.groups"/>. Группа в исключённой папке
    /// (<see cref="DataTestsSettings"/>) не проверяется. Пустая группа — предупреждение: билд она не ломает,
    /// но обычно это остаток удалённого контента.
    /// </remarks>
    public sealed class AddressableGroupsCheck : IDataCheck
    {
        public const string CheckId = "addressable-groups";

        private const string CategoryOk = "ok";
        private const string CategoryEmpty = "empty-group";
        private const string CategoryMissing = "missing-group";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryEmpty, "Пустая группа", FindingSeverity.Warning),
            new(CategoryMissing, "Потерянная группа", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Addressable Groups";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables == null)
                throw new InvalidOperationException(
                    "[DataTests] Addressable Asset Settings не созданы: Window → Asset Management → Addressables → Groups.");

            var settingsPath = AssetDatabase.GetAssetPath(addressables);
            var groups = addressables.groups;
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;

            for (var i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                if (progress.Report(group != null ? group.Name : settingsPath, (float)i / groups.Count))
                    throw new OperationCanceledException();

                if (group == null)
                {
                    scanned++;
                    var location = new FindingLocation(settingsPath, 0, "AddressableAssetSettings",
                        $"m_GroupAssets[{i}]");
                    findings.Add(new CheckFinding(location, null, null, CategoryMissing,
                        "ассет группы удалён, ссылка в настройках осталась"));
                    continue;
                }

                var groupPath = AssetDatabase.GetAssetPath(group);
                if (ProjectFiles.IsExcluded(groupPath, settings))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                var entries = group.entries.Count;
                var groupLocation = new FindingLocation(groupPath, 0, $"Группа «{group.Name}»", "entries", group.Name);
                findings.Add(entries == 0
                    ? new CheckFinding(groupLocation, group.Name, groupPath, CategoryEmpty, "нет ни одной записи")
                    : new CheckFinding(groupLocation, group.Name, groupPath, CategoryOk, $"записей: {entries}"));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Addressable Groups", false, DataTestsMenu.ChecksPriority + 1)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<AddressableGroupsCheck>();
    }
}
