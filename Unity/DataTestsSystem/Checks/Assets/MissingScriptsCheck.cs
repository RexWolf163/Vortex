using System;
using System.Collections.Generic;
using System.IO;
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
    /// Missing Script: компоненты и ScriptableObject, чей скрипт не находится. Читает YAML префабов, сцен и
    /// ассетов без загрузки объектов; каждая ссылка <c>m_Script</c> — одна находка.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>«Missing Script» — GUID скрипта не известен проекту, файл удалён или ссылка пустая
    /// (<c>m_Script: {fileID: 0}</c> у MonoBehaviour);</item>
    /// <item>«Класс не найден» — файл скрипта есть, но класса в нём Unity не видит (имя файла ≠ имя класса,
    /// ошибка компиляции, класс удалён из DLL).</item>
    /// </list>
    /// Имя бывшего класса берётся из <c>m_EditorClassIdentifier</c>, если Unity его сохранила.
    /// </remarks>
    public sealed class MissingScriptsCheck : IDataCheck
    {
        public const string CheckId = "missing-scripts";

        private const string CategoryOk = "ok";
        private const string CategoryMissing = "missing-script";
        private const string CategoryNoClass = "no-class";

        /// <summary>fileID скрипта-файла (.cs); иное значение — класс внутри DLL.</summary>
        private const long ScriptFileFileId = 11500000;

        private static readonly string[] Extensions = { ".prefab", ".unity", ".asset", ".playable" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryMissing, "Missing Script", FindingSeverity.Error),
            new(CategoryNoClass, "Класс не найден", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Missing Scripts";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var files = ProjectFiles.Collect(Extensions, settings);
            var resolver = new AssetGuidResolver();
            var classCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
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
                if (text.IndexOf("m_Script:", StringComparison.Ordinal) < 0)
                    continue;

                var documents = UnityYamlReader.Read(text, new List<UnityYamlReference>());
                var gameObjects = UnityYamlReader.GameObjectNames(documents);
                foreach (var doc in documents)
                {
                    if (doc.Stripped || (doc.ScriptGuid == null && doc.ClassId != UnityYamlReader.ClassMonoBehaviour))
                        continue;

                    var label = UnityYamlReader.OwnerLabel(doc, gameObjects, scriptNames, out var ownerKey);
                    var location = new FindingLocation(path, doc.FileId, label, "m_Script", ownerKey);
                    findings.Add(Classify(doc, location, resolver, classCache));
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        private static CheckFinding Classify(UnityYamlDocument doc, FindingLocation location,
            AssetGuidResolver resolver, Dictionary<string, bool> classCache)
        {
            if (doc.ScriptGuid == null)
                return new CheckFinding(location, null, null, CategoryMissing, "ссылка на скрипт пустая");

            if (!resolver.TryResolve(doc.ScriptGuid, out var scriptPath))
                return new CheckFinding(location, doc.ScriptGuid, null, CategoryMissing,
                    "GUID скрипта не найден в проекте");

            var key = $"{doc.ScriptGuid}:{doc.ScriptFileId}";
            if (!classCache.TryGetValue(key, out var hasClass))
            {
                hasClass = HasClass(scriptPath, doc.ScriptFileId);
                classCache[key] = hasClass;
            }

            return hasClass
                ? new CheckFinding(location, doc.ScriptGuid, scriptPath, CategoryOk)
                : new CheckFinding(location, doc.ScriptGuid, scriptPath, CategoryNoClass,
                    doc.ScriptFileId == ScriptFileFileId
                        ? "файл скрипта есть, класс не найден (имя файла ≠ имя класса или ошибка компиляции)"
                        : $"в сборке нет класса с fileID {doc.ScriptFileId}");
        }

        private static bool HasClass(string scriptPath, long fileId)
        {
            if (fileId == ScriptFileFileId)
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                return script != null && script.GetClass() != null;
            }

            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(scriptPath))
                if (obj is MonoScript script &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out _, out long localId) &&
                    localId == fileId)
                    return script.GetClass() != null;
            return false;
        }

        [MenuItem(DataTestsMenu.Root + "Missing Scripts", false, DataTestsMenu.ChecksPriority + 20)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<MissingScriptsCheck>();
    }
}
