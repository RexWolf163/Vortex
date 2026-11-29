using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;

namespace Vortex.Unity.DataTestsSystem.Checks.Assets
{
    /// <summary>
    /// Битые ссылки на объекты: каждое <c>{fileID, guid, type}</c> в YAML префабов, сцен, ассетов, материалов,
    /// анимаций и контроллеров — как его покажет инспектор.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>«Missing» (ошибка) — файл цели есть, а объекта с этим <c>fileID</c> в нём нет: инспектор показывает
    /// Missing. Проверяется для целей в текстовом YAML (префабы, ассеты, материалы…); под-объекты
    /// импортированных файлов (спрайты текстуры, меши модели) — вне модели;</item>
    /// <item>«None» (норма) — GUID удалённого ассета: Unity не находит файл и показывает None — это пустое поле,
    /// в YAML остался только мусорный GUID;</item>
    /// <item>«Переопределение без цели» (предупреждение) — переопределение экземпляра префаба указывает на объект,
    /// которого в исходном префабе больше нет (чистится «Remove Unused Overrides»; кнопка «Исправить» делает это
    /// пакетно — <see cref="UnusedOverridesFixer"/>).</item>
    /// </list>
    /// Ссылки <c>m_Script</c> не проверяются — это «Missing Scripts». Встроенные ресурсы Unity считаются целыми.
    /// </remarks>
    public sealed class BrokenReferencesCheck : IFixableCheck
    {
        public const string CheckId = "broken-references";

        private const string CategoryOk = "ok";
        private const string CategoryNone = "none";
        private const string CategoryMissing = "missing-object";
        private const string CategoryUnusedOverride = "unused-override";
        private const string CategoryUnparsed = "unparsed";

        /// <summary>fileID корня префаба в ссылках <c>m_SourcePrefab</c> (документа с таким id в файле нет).</summary>
        private const long PrefabAssetFileId = 100100000;

        private static readonly string[] Extensions =
        {
            ".prefab", ".unity", ".asset", ".mat", ".controller", ".overrideController", ".anim", ".playable",
            ".mask", ".spriteatlas", ".spriteatlasv2", ".guiskin", ".fontsettings", ".renderTexture", ".cubemap",
            ".terrainlayer", ".signal", ".preset", ".lighting", ".physicMaterial", ".physicsMaterial2D"
        };

        private static readonly HashSet<string> YamlExtensions = new(Extensions, StringComparer.OrdinalIgnoreCase);
        private static readonly Regex DocumentIdRegex = new(@"^--- !u!\d+ &(-?\d+)", RegexOptions.Compiled | RegexOptions.Multiline);

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryMissing, "Missing", FindingSeverity.Error),
            new(CategoryUnusedOverride, "Переопределение без цели", FindingSeverity.Warning),
            new(CategoryNone, "None (ассета нет)", FindingSeverity.Ok),
            new(CategoryUnparsed, "Не разобрано", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Broken References";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var files = ProjectFiles.Collect(Extensions, settings);
            var resolver = new AssetGuidResolver();
            var documentIds = new Dictionary<string, HashSet<long>>(StringComparer.Ordinal);
            var scriptNames = new Dictionary<string, string>();
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;

            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, (float)i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(path);
                if (!UnityYamlReader.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                var references = new List<UnityYamlReference>();
                var documents = UnityYamlReader.Read(text, references);
                if (references.Count == 0)
                    continue;

                var gameObjects = UnityYamlReader.GameObjectNames(documents);
                foreach (var reference in references)
                {
                    if (reference.Path == "m_Script")
                        continue;

                    var label = UnityYamlReader.OwnerLabel(reference.Document, gameObjects, scriptNames,
                        out var ownerKey);
                    var location = new FindingLocation(path, reference.Document.FileId, label,
                        UnityYamlReader.FormatPropertyPath(reference.Path), ownerKey, reference.Line);
                    findings.Add(Classify(reference, location, resolver, documentIds));
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        public bool CanFix(string categoryId) => categoryId == CategoryUnusedOverride;

        public string DescribeFix(string categoryId) => UnusedOverridesFixer.Description;

        public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress)
        {
            if (!CanFix(categoryId))
                throw new ArgumentException($"Категория «{categoryId}» не исправляется.", nameof(categoryId));
            return UnusedOverridesFixer.Fix(findings, ignored, progress);
        }

        private static CheckFinding Classify(UnityYamlReference reference, FindingLocation location,
            AssetGuidResolver resolver, Dictionary<string, HashSet<long>> documentIds)
        {
            if (!AssetGuidResolver.IsGuid(reference.Guid))
                return new CheckFinding(location, reference.Guid, null, CategoryUnparsed, "guid не похож на GUID");

            if (!resolver.TryResolve(reference.Guid, out var targetPath))
                return new CheckFinding(location, reference.Guid, null, CategoryNone,
                    "ассет удалён — в инспекторе None; в YAML остался GUID");

            if (reference.FileId == PrefabAssetFileId || HasObject(targetPath, reference.FileId, documentIds))
                return new CheckFinding(location, reference.Guid, targetPath, CategoryOk);

            var isOverrideTarget = reference.Path.EndsWith(".target", StringComparison.Ordinal) &&
                                   reference.Path.IndexOf(".m_Modifications[", StringComparison.Ordinal) >= 0;
            return isOverrideTarget
                ? new CheckFinding(location, reference.Guid, targetPath, CategoryUnusedOverride,
                    $"в исходном префабе нет объекта fileID {reference.FileId}")
                : new CheckFinding(location, reference.Guid, targetPath, CategoryMissing,
                    $"в файле нет объекта fileID {reference.FileId} — в инспекторе Missing");
        }

        /// <summary>
        /// Есть ли объект в файле цели. Всегда true — проверка невозможна — для файлов не в текстовом YAML
        /// (текстуры, модели, звук…) и для файлов с экземплярами префабов: id унаследованных объектов
        /// вычисляются Unity и в заголовках документов не записаны.
        /// </summary>
        private static bool HasObject(string targetPath, long fileId, Dictionary<string, HashSet<long>> cache)
        {
            if (!YamlExtensions.Contains(Path.GetExtension(targetPath)))
                return true;

            if (!cache.TryGetValue(targetPath, out var ids))
            {
                ids = null;
                if (File.Exists(targetPath))
                {
                    var text = File.ReadAllText(targetPath);
                    if (UnityYamlReader.IsTextYaml(text) && text.IndexOf("--- !u!1001 ", StringComparison.Ordinal) < 0)
                    {
                        ids = new HashSet<long>();
                        foreach (Match match in DocumentIdRegex.Matches(text))
                            ids.Add(long.Parse(match.Groups[1].Value));
                    }
                }

                cache[targetPath] = ids;
            }

            return ids == null || ids.Contains(fileId);
        }

        [MenuItem(DataTestsMenu.Root + "Broken References", false, DataTestsMenu.ChecksPriority + 21)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<BrokenReferencesCheck>();
    }
}
