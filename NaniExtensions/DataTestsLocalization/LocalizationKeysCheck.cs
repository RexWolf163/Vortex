using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using Vortex.NaniExtensions.LocalizationSystem.Presets;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;
using Vortex.Unity.LocalizationSystem;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Ключи Vortex-локализации в префабах, сценах и ассетах: значение каждого поля с
    /// <see cref="LocalizationKeyAttribute"/> есть среди ключей <c>LocalizationPreset</c> (без учёта регистра,
    /// как индекс локализации).
    /// </summary>
    /// <remarks>
    /// Значения читаются из YAML: прямые поля компонента или ассета (включая вложенные классы и списки), объекты
    /// <c>[SerializeReference]</c> и переопределения в экземплярах префабов (тип цели — по исходному префабу).
    /// Ключ рядом с <c>useLocalization: 0</c> не проверяется — текст выводится как есть. Пустой ключ не
    /// проверяется. Вне модели: ключи без атрибута и ключи, собираемые в коде (префикс + id, формат).
    /// </remarks>
    public sealed class LocalizationKeysCheck : IDataCheck
    {
        public const string CheckId = "nani-localization-keys";

        private const string CategoryOk = "ok";
        private const string CategoryMissing = "missing-key";
        private const string UseLocalization = "useLocalization";

        private static readonly Regex IndexRegex = new(@"\[\d+\]", RegexOptions.Compiled);
        private static readonly Regex RefIdsRegex = new(@"^references\.RefIds\[(\d+)\]\.(type|data\.(.+))$", RegexOptions.Compiled);
        private static readonly Regex ModRegex = new(@"\.m_Modifications\[(\d+)\]\.(propertyPath|value|target)$", RegexOptions.Compiled);
        private static readonly Regex ClassRegex = new(@"class:\s*'?([^',}]*)'?,\s*ns:\s*'?([^',}]*)'?,\s*asm:\s*'?([^',}]*)'?", RegexOptions.Compiled);

        private static readonly string[] Extensions = { ".prefab", ".unity", ".asset" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryMissing, "Ключ не найден", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Localization Keys";

        /// <summary>Разобранный файл: документы и значения по документам (только нужные проверке).</summary>
        private sealed class ParsedFile
        {
            public List<UnityYamlDocument> Documents;
            public Dictionary<long, string> GameObjects;
            public Dictionary<UnityYamlDocument, List<(string path, string value, int line)>> Scalars;
            public Dictionary<UnityYamlDocument, Dictionary<string, UnityYamlReference>> References;
        }

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var keys = LoadKeys(out var presetPath);
            var fields = new LocalizationKeyFields();
            var files = ProjectFiles.Collect(Extensions, settings);
            var sources = new Dictionary<string, ParsedFile>(StringComparer.OrdinalIgnoreCase);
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
                if (!MayContainKeys(text, fields))
                    continue;

                var file = Parse(text, fields);
                foreach (var doc in file.Documents)
                {
                    if (doc.Stripped || !file.Scalars.TryGetValue(doc, out var scalars))
                        continue;

                    var label = UnityYamlReader.OwnerLabel(doc, file.GameObjects, scriptNames, out var ownerKey);
                    foreach (var (propertyPath, key, line) in CollectKeys(doc, scalars, file, fields, sources))
                    {
                        var location = new FindingLocation(path, doc.FileId, label, propertyPath, ownerKey, line);
                        findings.Add(keys.Contains(key)
                            ? new CheckFinding(location, key, presetPath, CategoryOk)
                            : new CheckFinding(location, key, presetPath, CategoryMissing,
                                "ключа нет в LocalizationPreset — в игре покажется ##!ключ!##"));
                    }
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Localization Keys", false, DataTestsMenu.ChecksPriority + 11)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<LocalizationKeysCheck>();

        #region Keys

        private static HashSet<string> LoadKeys(out string presetPath)
        {
            presetPath = null;
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(LocalizationPreset)}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var preset = AssetDatabase.LoadAssetAtPath<LocalizationPreset>(path);
                if (preset == null)
                    continue;
                presetPath ??= path;
                var localeData = new SerializedObject(preset).FindProperty("localeData");
                for (var i = 0; i < localeData.arraySize; i++)
                    keys.Add(localeData.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue);
            }

            if (presetPath == null)
                throw new InvalidOperationException("[DataTests] LocalizationPreset не найден — не с чем сверять ключи.");
            return keys;
        }

        private static bool MayContainKeys(string text, LocalizationKeyFields fields)
        {
            foreach (var name in fields.FieldNames)
                if (text.IndexOf(name, StringComparison.Ordinal) >= 0)
                    return true;
            return false;
        }

        #endregion

        #region Parsing

        private static ParsedFile Parse(string text, LocalizationKeyFields fields)
        {
            var file = new ParsedFile
            {
                Scalars = new Dictionary<UnityYamlDocument, List<(string, string, int)>>(),
                References = new Dictionary<UnityYamlDocument, Dictionary<string, UnityYamlReference>>()
            };
            var references = new List<UnityYamlReference>();
            file.Documents = UnityYamlReader.Read(text, references, (doc, path, value, line) =>
            {
                if (!IsInteresting(path, fields))
                    return;
                if (!file.Scalars.TryGetValue(doc, out var list))
                    file.Scalars[doc] = list = new List<(string, string, int)>();
                list.Add((path, value, line));
            });

            foreach (var reference in references)
            {
                if (!reference.Path.EndsWith(".target", StringComparison.Ordinal))
                    continue;
                if (!file.References.TryGetValue(reference.Document, out var map))
                    file.References[reference.Document] = map = new Dictionary<string, UnityYamlReference>();
                map[reference.Path] = reference;
            }

            file.GameObjects = UnityYamlReader.GameObjectNames(file.Documents);
            return file;
        }

        /// <summary>Значение может понадобиться: поле-ключ, useLocalization, тип SerializeReference, переопределение.</summary>
        private static bool IsInteresting(string path, LocalizationKeyFields fields)
        {
            if (path.IndexOf(".m_Modifications[", StringComparison.Ordinal) >= 0)
                return true;
            if (path.StartsWith("references.RefIds[", StringComparison.Ordinal) &&
                path.EndsWith("].type", StringComparison.Ordinal))
                return true;

            var name = LastSegment(path);
            return name == UseLocalization || fields.FieldNames.Contains(name);
        }

        private static string LastSegment(string path)
        {
            var trimmed = IndexRegex.Replace(path, string.Empty);
            var dot = trimmed.LastIndexOf('.');
            return dot >= 0 ? trimmed.Substring(dot + 1) : trimmed;
        }

        private static string Normalize(string path) => IndexRegex.Replace(path, "[]");

        #endregion

        #region Keys of a document

        private static IEnumerable<(string path, string key, int line)> CollectKeys(UnityYamlDocument doc,
            List<(string path, string value, int line)> scalars, ParsedFile file, LocalizationKeyFields fields,
            Dictionary<string, ParsedFile> sources)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (path, value, _) in scalars)
                values[path] = value;

            if (doc.ClassId == UnityYamlReader.ClassPrefabInstance)
            {
                foreach (var item in CollectModificationKeys(doc, scalars, file, fields, sources))
                    yield return item;
                yield break;
            }

            var rootPaths = fields.PathsOf(DocumentType(doc, fields));
            var refTypes = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (var (path, value, line) in scalars)
            {
                var refMatch = RefIdsRegex.Match(path);
                if (refMatch.Success)
                {
                    var index = refMatch.Groups[1].Value;
                    if (refMatch.Groups[2].Value == "type")
                    {
                        refTypes[index] = SerializeReferenceType(value, fields);
                        continue;
                    }

                    var relative = refMatch.Groups[3].Value;
                    if (!refTypes.TryGetValue(index, out var refType) ||
                        !fields.PathsOf(refType).Contains(Normalize(relative)))
                        continue;
                    if (IsLocalizationOff(values, $"references.RefIds[{index}].data.", relative))
                        continue;
                    if (value.Length > 0)
                        yield return (relative, value, line);
                    continue;
                }

                if (!rootPaths.Contains(Normalize(path)) || IsLocalizationOff(values, string.Empty, path))
                    continue;
                if (value.Length > 0)
                    yield return (path, value, line);
            }
        }

        private static IEnumerable<(string path, string key, int line)> CollectModificationKeys(UnityYamlDocument doc,
            List<(string path, string value, int line)> scalars, ParsedFile file, LocalizationKeyFields fields,
            Dictionary<string, ParsedFile> sources)
        {
            var items = new SortedDictionary<int, (string propertyPath, string value, int line)>();
            foreach (var (path, value, line) in scalars)
            {
                var match = ModRegex.Match(path);
                if (!match.Success)
                    continue;
                var index = int.Parse(match.Groups[1].Value);
                items.TryGetValue(index, out var item);
                if (match.Groups[2].Value == "propertyPath")
                    item = (value, item.value, item.line);
                else if (match.Groups[2].Value == "value")
                    item = (item.propertyPath, value, line);
                items[index] = item;
            }

            file.References.TryGetValue(doc, out var targets);
            foreach (var (index, item) in items)
            {
                if (string.IsNullOrEmpty(item.propertyPath) || string.IsNullOrEmpty(item.value) || targets == null)
                    continue;
                var relative = UnityYamlReader.FormatPropertyPath(item.propertyPath);
                if (!fields.FieldNames.Contains(LastSegment(relative)))
                    continue;

                var targetKey = FindTarget(targets, index);
                if (targetKey == null)
                    continue;
                var target = targets[targetKey];
                var targetType = TargetType(target, fields, sources, out var source, out var sourceDoc);
                if (!fields.PathsOf(targetType).Contains(Normalize(relative)))
                    continue;
                if (IsModificationLocalizationOff(items, targets, target, relative, source, sourceDoc))
                    continue;

                yield return (relative, item.value, item.line);
            }
        }

        private static string FindTarget(Dictionary<string, UnityYamlReference> targets, int index)
        {
            foreach (var key in targets.Keys)
                if (key.EndsWith($".m_Modifications[{index}].target", StringComparison.Ordinal))
                    return key;
            return null;
        }

        /// <summary>
        /// Рядом с ключом <c>useLocalization: 0</c>: сперва переопределение в том же экземпляре, затем значение
        /// в исходном префабе.
        /// </summary>
        private static bool IsModificationLocalizationOff(
            SortedDictionary<int, (string propertyPath, string value, int line)> items,
            Dictionary<string, UnityYamlReference> targets, UnityYamlReference target, string relative,
            ParsedFile source, UnityYamlDocument sourceDoc)
        {
            var flagPath = ContainerOf(relative) + UseLocalization;
            foreach (var (index, item) in items)
            {
                if (item.propertyPath == null ||
                    UnityYamlReader.FormatPropertyPath(item.propertyPath) != flagPath)
                    continue;
                var key = FindTarget(targets, index);
                if (key != null && targets[key].FileId == target.FileId && targets[key].Guid == target.Guid)
                    return item.value == "0";
            }

            if (source == null || sourceDoc == null || !source.Scalars.TryGetValue(sourceDoc, out var scalars))
                return false;
            foreach (var (path, value, _) in scalars)
                if (path == flagPath)
                    return value == "0";
            return false;
        }

        private static bool IsLocalizationOff(Dictionary<string, string> values, string prefix, string keyPath) =>
            values.TryGetValue(prefix + ContainerOf(keyPath) + UseLocalization, out var flag) && flag == "0";

        /// <summary>Путь контейнера ключа с завершающей точкой («a[0].b.key» → «a[0].b.»; «key» → «»).</summary>
        private static string ContainerOf(string path)
        {
            // Элемент списка ключей: контейнер — объект, которому принадлежит список.
            var trimmed = path.EndsWith("]", StringComparison.Ordinal) ? path.Substring(0, path.LastIndexOf('[')) : path;
            var dot = trimmed.LastIndexOf('.');
            return dot >= 0 ? trimmed.Substring(0, dot + 1) : string.Empty;
        }

        #endregion

        #region Types

        private static Type DocumentType(UnityYamlDocument doc, LocalizationKeyFields fields)
        {
            var identifier = doc.EditorClassIdentifier;
            if (!string.IsNullOrEmpty(identifier))
            {
                var sep = identifier.IndexOf("::", StringComparison.Ordinal);
                var type = sep >= 0
                    ? fields.ResolveType(identifier.Substring(0, sep), identifier.Substring(sep + 2))
                    : fields.ResolveType(null, identifier);
                if (type != null)
                    return type;
            }

            if (string.IsNullOrEmpty(doc.ScriptGuid))
                return null;
            var scriptPath = AssetDatabase.GUIDToAssetPath(doc.ScriptGuid);
            var script = string.IsNullOrEmpty(scriptPath) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            return script != null ? script.GetClass() : null;
        }

        private static Type SerializeReferenceType(string value, LocalizationKeyFields fields)
        {
            var match = ClassRegex.Match(value);
            if (!match.Success)
                return null;
            var ns = match.Groups[2].Value.Trim();
            var name = match.Groups[1].Value.Trim();
            return fields.ResolveType(match.Groups[3].Value.Trim(), ns.Length > 0 ? $"{ns}.{name}" : name);
        }

        /// <summary>Тип объекта-цели переопределения: документ с его fileID в исходном префабе.</summary>
        private static Type TargetType(UnityYamlReference target, LocalizationKeyFields fields,
            Dictionary<string, ParsedFile> sources, out ParsedFile source, out UnityYamlDocument sourceDoc)
        {
            sourceDoc = null;
            if (!sources.TryGetValue(target.Guid, out source))
            {
                var path = AssetDatabase.GUIDToAssetPath(target.Guid);
                source = !string.IsNullOrEmpty(path) && File.Exists(path) ? ParseSource(path, fields) : null;
                sources[target.Guid] = source;
            }

            if (source == null)
                return null;
            foreach (var doc in source.Documents)
                if (doc.FileId == target.FileId)
                {
                    sourceDoc = doc;
                    return doc.Stripped ? null : DocumentType(doc, fields);
                }

            return null;
        }

        private static ParsedFile ParseSource(string path, LocalizationKeyFields fields)
        {
            var text = File.ReadAllText(path);
            return UnityYamlReader.IsTextYaml(text) ? Parse(text, fields) : null;
        }

        #endregion
    }
}
