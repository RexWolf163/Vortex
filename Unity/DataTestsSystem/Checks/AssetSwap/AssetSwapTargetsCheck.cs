using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.AssetSwapSystem;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.Unity.DataTestsSystem.Checks.AssetSwap
{
    /// <summary>
    /// AssetSwap Targets: у цели подмены, лежащей в папке <c>Resources</c>, не должно быть двойника — другого ассета
    /// точно такого же типа в папках <c>Resources</c>, который подменой не управляется.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Цели — ассеты с меткой <c>AssetGroup{N}</c> групп из <see cref="AssetSwapController.GetGroups"/>. Метка
    /// сверяется точно: поиск Unity по метке — по подстроке.</item>
    /// <item>Двойник опасен тем, что подмена меняет только цель, а код, берущий ассет по типу, может загрузить
    /// двойника с прежним содержимым.</item>
    /// <item>Двойники ищутся только у целей-<see cref="ScriptableObject"/>: для текстур, префабов и прочего «тот же
    /// тип в Resources» — обычное дело. Другая цель подмены двойником не считается: ею подмена управляет.</item>
    /// <item>Только чтение. Двойник в исключённой папке — тоже находка: в сборку он попадает.</item>
    /// </list>
    /// </remarks>
    public sealed class AssetSwapTargetsCheck : IDataCheck
    {
        public const string CheckId = "assetswap-targets";

        private const string CategoryOk = "ok";
        private const string CategoryTwin = "twin";

        private const string ScriptExtension = ".cs";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryTwin, "Двойник цели", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "AssetSwap Targets";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var targets = CollectTargets();
            var paths = new List<string>(targets.Keys);
            paths.Sort(StringComparer.Ordinal);

            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                if (progress.Report(path, (float)i / paths.Count))
                    throw new OperationCanceledException();

                if (ProjectFiles.IsExcluded(path, settings))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                CheckTarget(path, string.Join(", ", targets[path]), targets, findings);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        // Путь цели → подписи её групп
        private static Dictionary<string, List<string>> CollectTargets()
        {
            var targets = new Dictionary<string, List<string>>();
            foreach (var group in AssetSwapController.GetGroups())
            {
                var label = $"AssetGroup{group.Index}";
                var title = string.IsNullOrEmpty(group.Comment) ? label : $"{group.Comment} ({label})";
                foreach (var guid in AssetDatabase.FindAssets($"l:{label}"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetDatabase.IsValidFolder(path) ||
                        path.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (Array.IndexOf(AssetDatabase.GetLabels(new GUID(guid)), label) < 0)
                        continue;

                    if (!targets.TryGetValue(path, out var titles))
                        targets[path] = titles = new List<string>();
                    titles.Add(title);
                }
            }

            return targets;
        }

        private static void CheckTarget(string path, string groups, Dictionary<string, List<string>> targets,
            List<CheckFinding> findings)
        {
            var type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (!SelfCheckResourcesDuplicates.IsInResources(path))
            {
                findings.Add(Ok(path, groups, "цель вне папок Resources"));
                return;
            }

            if (!typeof(ScriptableObject).IsAssignableFrom(type))
            {
                findings.Add(Ok(path, groups,
                    $"тип {(type != null ? type.Name : "не определён")}: двойники ищутся только у ScriptableObject"));
                return;
            }

            var hasTwin = false;
            foreach (var other in SelfCheckResourcesDuplicates.FindOthersInResources(path, type))
            {
                if (targets.ContainsKey(other))
                    continue;

                hasTwin = true;
                findings.Add(new CheckFinding(new FindingLocation(path, 0, groups, other), type.Name, other,
                    CategoryTwin,
                    $"в папках Resources есть ещё один ассет типа {type.Name}, подмена его не меняет: код, берущий " +
                    "ассет по типу, может загрузить его вместо цели"));
            }

            if (!hasTwin)
                findings.Add(Ok(path, groups, null));
        }

        private static CheckFinding Ok(string path, string groups, string details) =>
            new(new FindingLocation(path, 0, groups, null), null, null, CategoryOk, details);

        [MenuItem(DataTestsMenu.Root + "AssetSwap Targets", false, DataTestsMenu.ChecksPriority + 62)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<AssetSwapTargetsCheck>();
    }
}
