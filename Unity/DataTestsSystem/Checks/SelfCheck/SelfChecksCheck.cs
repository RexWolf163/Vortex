using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;
using Object = UnityEngine.Object;

namespace Vortex.Unity.DataTestsSystem.Checks.SelfCheck
{
    /// <summary>
    /// Self Checks: собирает ответы всех реализаций <see cref="ISelfCheck"/> — MonoBehaviour в префабах,
    /// ScriptableObject в ассетах и объектов открытых сцен.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Типы — через <see cref="TypeCache"/>: неабстрактные MonoBehaviour и ScriptableObject.</item>
    /// <item>Файлы <c>.prefab</c> и <c>.asset</c> отбираются по тексту: в файле есть GUID скрипта такого типа
    /// либо префаб вложен или унаследован от уже отобранного (<c>m_SourcePrefab</c>, транзитивно). Грузятся
    /// только отобранные файлы.</item>
    /// <item>Открытые сцены проверяются в текущем состоянии в памяти, включая несохранённые правки.
    /// Префаб в Prefab Mode — по файлу на диске.</item>
    /// <item>Каждый экземпляр — свои находки или одно «OK». Исключение или <c>null</c> из самопроверки —
    /// находка «Исключение», обход продолжается.</item>
    /// </list>
    /// </remarks>
    public sealed class SelfChecksCheck : IDataCheck
    {
        public const string CheckId = "self-checks";

        private const string CategoryOk = "ok";
        private const string CategoryError = "error";
        private const string CategoryWarning = "warning";
        private const string CategoryNoContext = "no-context";
        private const string CategoryException = "exception";

        private static readonly string[] Extensions = { ".prefab", ".asset" };

        private static readonly Regex SourcePrefabRegex =
            new(@"m_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]{32})", RegexOptions.Compiled);

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryError, "Ошибка", FindingSeverity.Error),
            new(CategoryWarning, "Предупреждение", FindingSeverity.Warning),
            new(CategoryNoContext, "Нет контекста", FindingSeverity.Warning),
            new(CategoryException, "Исключение", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Self Checks";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var scriptGuids = CollectScriptGuids();
            var files = ProjectFiles.Collect(Extensions, settings);
            var candidates = SelectFiles(files, scriptGuids, progress, out var scanned, out var skipped);

            for (var i = 0; i < candidates.Count; i++)
            {
                var path = candidates[i];
                if (progress.Report(path, (float)i / candidates.Count))
                    throw new OperationCanceledException();

                if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (root != null)
                        CheckGameObject(root, path, findings);
                    continue;
                }

                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (obj is ISelfCheck check)
                        Evaluate(check, obj, path, OwnerLabel(obj), findings);
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                    continue;
                if (!string.IsNullOrEmpty(scene.path) && ProjectFiles.IsExcluded(scene.path, settings))
                    continue;

                var path = string.IsNullOrEmpty(scene.path)
                    ? $"{(string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name)} (не сохранена)"
                    : scene.path;
                if (progress.Report(path, 1f))
                    throw new OperationCanceledException();

                scanned++;
                foreach (var root in scene.GetRootGameObjects())
                    CheckGameObject(root, path, findings);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        // GUID скриптов неабстрактных MonoBehaviour и ScriptableObject с ISelfCheck
        private static HashSet<string> CollectScriptGuids()
        {
            var types = new HashSet<Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<ISelfCheck>())
                if (!type.IsAbstract && (typeof(MonoBehaviour).IsAssignableFrom(type) ||
                                         typeof(ScriptableObject).IsAssignableFrom(type)))
                    types.Add(type);

            var guids = new HashSet<string>();
            if (types.Count == 0)
                return guids;

            var found = new HashSet<Type>();
            foreach (var script in MonoImporter.GetAllRuntimeMonoScripts())
                AddScript(script, types, found, guids);

            // Скрипты Editor-сборок (ScriptableObject настроек редактора) — поиском по имени класса
            foreach (var type in types)
            {
                if (found.Contains(type))
                    continue;
                foreach (var guid in AssetDatabase.FindAssets($"t:MonoScript {type.Name}"))
                    AddScript(AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid)), types,
                        found, guids);
            }

            return guids;
        }

        private static void AddScript(MonoScript script, HashSet<Type> types, HashSet<Type> found,
            HashSet<string> guids)
        {
            if (script == null)
                return;
            var type = script.GetClass();
            if (type == null || !types.Contains(type))
                return;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out var guid, out long _))
                return;
            found.Add(type);
            guids.Add(guid);
        }

        // Файлы с GUID скрипта и префабы, вложенные или унаследованные от отобранных (транзитивно)
        private static List<string> SelectFiles(List<string> files, HashSet<string> scriptGuids,
            ICheckProgress progress, out int scanned, out int skipped)
        {
            scanned = 0;
            skipped = 0;
            var selected = new HashSet<string>();
            if (scriptGuids.Count == 0)
                return new List<string>();

            var markers = new List<string>();
            foreach (var guid in scriptGuids)
                markers.Add("guid: " + guid);

            var prefabGuids = new Dictionary<string, string>();      // GUID префаба → путь
            var sources = new Dictionary<string, List<string>>();    // путь префаба → GUID исходных префабов

            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, (float)i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(path, Encoding.UTF8);
                if (!UnityYamlReader.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                foreach (var marker in markers)
                    if (text.IndexOf(marker, StringComparison.Ordinal) >= 0)
                    {
                        selected.Add(path);
                        break;
                    }

                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    continue;

                prefabGuids[AssetDatabase.AssetPathToGUID(path)] = path;
                var matches = SourcePrefabRegex.Matches(text);
                if (matches.Count == 0)
                    continue;
                var list = new List<string>(matches.Count);
                foreach (Match match in matches)
                    list.Add(match.Groups[1].Value);
                sources[path] = list;
            }

            bool changed;
            do
            {
                changed = false;
                foreach (var pair in sources)
                {
                    if (selected.Contains(pair.Key))
                        continue;
                    foreach (var guid in pair.Value)
                        if (prefabGuids.TryGetValue(guid, out var sourcePath) && selected.Contains(sourcePath))
                        {
                            selected.Add(pair.Key);
                            changed = true;
                            break;
                        }
                }
            } while (changed);

            var result = new List<string>(selected);
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static void CheckGameObject(GameObject root, string path, List<CheckFinding> findings)
        {
            foreach (var check in root.GetComponentsInChildren<ISelfCheck>(true))
            {
                var component = (Component)check;
                Evaluate(check, component, path, OwnerLabel(component), findings);
            }
        }

        private static void Evaluate(ISelfCheck check, Object owner, string path, string ownerLabel,
            List<CheckFinding> findings)
        {
            var localId = LocalObjectIds.Get(owner);
            var ownerKey = owner.GetType().Name;

            IReadOnlyList<SelfCheckIssue> issues;
            try
            {
                issues = check.SelfCheck() ?? throw new InvalidOperationException("SelfCheck вернул null.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, owner);
                var location = new FindingLocation(path, localId, ownerLabel, null, ownerKey);
                findings.Add(new CheckFinding(location, null, null, CategoryException,
                    $"{exception.GetBaseException().GetType().Name}: {exception.GetBaseException().Message}"));
                return;
            }

            if (issues.Count == 0)
            {
                findings.Add(new CheckFinding(new FindingLocation(path, localId, ownerLabel, null, ownerKey), null,
                    null, CategoryOk));
                return;
            }

            foreach (var issue in issues)
            {
                var location = new FindingLocation(path, localId, ownerLabel, issue.Field, ownerKey);
                findings.Add(new CheckFinding(location, null, null, ToCategory(issue.Kind), issue.Message));
            }
        }

        private static string ToCategory(SelfCheckIssueKind kind) => kind switch
        {
            SelfCheckIssueKind.Error => CategoryError,
            SelfCheckIssueKind.Warning => CategoryWarning,
            SelfCheckIssueKind.NoContext => CategoryNoContext,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид замечания.")
        };

        private static string OwnerLabel(Object owner)
        {
            if (owner is not Component component)
                return $"{owner.GetType().Name} «{owner.name}»";

            var builder = new StringBuilder(component.name);
            for (var parent = component.transform.parent; parent != null; parent = parent.parent)
                builder.Insert(0, parent.name + "/");
            return $"{owner.GetType().Name} @ {builder}";
        }

        [MenuItem(DataTestsMenu.Root + "Self Checks", false, DataTestsMenu.ChecksPriority + 60)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<SelfChecksCheck>();
    }
}
