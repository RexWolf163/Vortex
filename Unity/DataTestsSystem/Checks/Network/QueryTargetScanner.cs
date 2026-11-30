using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Yaml;
using Vortex.Unity.NetworkSystem.Model;
using Object = UnityEngine.Object;

namespace Vortex.Unity.DataTestsSystem.Checks.Network
{
    /// <summary>
    /// Поиск полей <see cref="QueryTarget"/> в тексте Unity YAML (префаб, ассет, сцена) и имён хостов в них.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Поле в компоненте или ScriptableObject, в том числе в массивах и вложенных классах: пути полей
    /// берутся рефлексией по типу скрипта (<see cref="QueryTargetPaths"/>).</item>
    /// <item>Внутри объекта <c>[SerializeReference]</c>: тип — из <c>references.RefIds[i].type</c>, путь
    /// восстанавливается до поля, которое держит <c>rid</c>.</item>
    /// <item>Переопределение <c>…host</c> в экземпляре префаба: тип поля определяется по объекту исходного
    /// префаба (<see cref="SerializedObject"/>); не определился — по совпадению пути с полем
    /// <see cref="QueryTarget"/> любого типа проекта, с пометкой.</item>
    /// </list>
    /// Пустой хост Unity пишет без значения, поэтому присутствие цели определяется по полю <c>method</c>.
    /// </remarks>
    internal sealed class QueryTargetScanner
    {
        private const string MethodKey = "method";
        private const string HostKey = "host";
        private const string DataPrefix = "data.";

        private static readonly Regex RefIdsItemRegex =
            new(@"^references\.RefIds\[(\d+)\]\.(rid|type|data\..+)$", RegexOptions.Compiled);

        private static readonly Regex RefTypeRegex =
            new(@"class:\s*([^,}]*),\s*ns:\s*([^,}]*),\s*asm:\s*([^,}]*)", RegexOptions.Compiled);

        private static readonly Regex InlineRidRegex = new(@"^\{rid:\s*(-?\d+)\}$", RegexOptions.Compiled);

        private static readonly Regex ModificationRegex =
            new(@"^m_Modification\.m_Modifications\[(\d+)\]\.(propertyPath|value|target)$", RegexOptions.Compiled);

        private readonly QueryTargetPaths _paths = new();
        private readonly Dictionary<string, Type> _scriptTypes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Type> _refTypes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<long, Object>> _sourceObjects = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _scriptNames = new(StringComparer.Ordinal);

        /// <summary>Все поля <see cref="QueryTarget"/> файла. Текст — текстовый YAML.</summary>
        public List<QueryTargetOccurrence> Scan(string assetPath, string text)
        {
            var result = new List<QueryTargetOccurrence>();
            if (text.IndexOf(HostKey, StringComparison.Ordinal) < 0)
                return result;

            var references = new List<UnityYamlReference>();
            var scalars = new Dictionary<UnityYamlDocument, List<Scalar>>();
            var documents = UnityYamlReader.Read(text, references, (doc, path, value, line) =>
            {
                if (!scalars.TryGetValue(doc, out var list))
                    scalars[doc] = list = new List<Scalar>();
                list.Add(new Scalar(path, value, line));
            });

            Dictionary<long, string> gameObjectNames = null;
            var found = new List<Found>();
            foreach (var doc in documents)
            {
                if (doc.Stripped || !scalars.TryGetValue(doc, out var docScalars))
                    continue;

                found.Clear();
                if (doc.ClassId == UnityYamlReader.ClassMonoBehaviour)
                    ScanObject(doc, docScalars, found);
                else if (doc.ClassId == UnityYamlReader.ClassPrefabInstance)
                    ScanModifications(doc, docScalars, references, found);
                if (found.Count == 0)
                    continue;

                gameObjectNames ??= UnityYamlReader.GameObjectNames(documents);
                var owner = UnityYamlReader.OwnerLabel(doc, gameObjectNames, _scriptNames, out var ownerKey);
                foreach (var item in found)
                    result.Add(new QueryTargetOccurrence(assetPath, doc.FileId,
                        item.ReferenceType == null ? owner : $"{owner} → {item.ReferenceType}", ownerKey,
                        item.Path, item.Host, item.Line, item.Note));
            }

            return result;
        }

        #region Объект и SerializeReference

        private void ScanObject(UnityYamlDocument doc, List<Scalar> scalars, List<Found> result)
        {
            var targets = new Dictionary<string, Target>(StringComparer.Ordinal);
            var refRids = new Dictionary<int, string>();
            var refTypes = new Dictionary<int, Type>();
            var refTargets = new Dictionary<int, Dictionary<string, Target>>();
            var ridUsages = new Dictionary<string, RidUsage>(StringComparer.Ordinal);

            foreach (var scalar in scalars)
            {
                var item = RefIdsItemRegex.Match(scalar.Path);
                if (!item.Success)
                {
                    if (!TryAddRidUsage(scalar, scalar.Path, null, ridUsages))
                        Track(targets, scalar);
                    continue;
                }

                var index = int.Parse(item.Groups[1].Value);
                var part = item.Groups[2].Value;
                if (part == "rid")
                    refRids[index] = scalar.Value;
                else if (part == "type")
                    refTypes[index] = ResolveRefType(scalar.Value);
                else
                {
                    var local = new Scalar(part.Substring(DataPrefix.Length), scalar.Value, scalar.Line);
                    if (TryAddRidUsage(local, local.Path, index, ridUsages))
                        continue;
                    if (!refTargets.TryGetValue(index, out var objectTargets))
                        refTargets[index] = objectTargets = new Dictionary<string, Target>(StringComparer.Ordinal);
                    Track(objectTargets, local);
                }
            }

            var type = targets.Count > 0 ? ScriptType(doc.ScriptGuid) : null;
            foreach (var pair in targets)
                if (_paths.Contains(type, pair.Key))
                    result.Add(new Found(null, pair.Key, pair.Value.Host, pair.Value.Line, null));

            foreach (var pair in refTargets)
            {
                if (!refTypes.TryGetValue(pair.Key, out var refType) || refType == null)
                    continue;
                foreach (var target in pair.Value)
                {
                    if (!_paths.Contains(refType, target.Key))
                        continue;

                    string note = null;
                    var holder = refRids.TryGetValue(pair.Key, out var rid)
                        ? ResolveRidPath(rid, ridUsages, refRids, 0)
                        : null;
                    if (holder == null)
                    {
                        holder = $"rid {rid ?? "?"}";
                        note = "не найдено поле, которое держит объект SerializeReference";
                    }

                    var path = target.Key.Length == 0 ? holder : $"{holder}.{target.Key}";
                    result.Add(new Found(refType.Name, path, target.Value.Host, target.Value.Line, note));
                }
            }
        }

        // Ссылка на объект SerializeReference: блочная «field:\n  rid: N» или встроенная «field: {rid: N}».
        // containerIndex — индекс RefIds, внутри данных которого лежит поле; null — поле самого объекта.
        private static bool TryAddRidUsage(Scalar scalar, string path, int? containerIndex,
            Dictionary<string, RidUsage> ridUsages)
        {
            string holder;
            string rid;
            var inline = InlineRidRegex.Match(scalar.Value);
            if (inline.Success)
            {
                holder = path;
                rid = inline.Groups[1].Value;
            }
            else if (TrySplit(path, "rid", out holder) && holder.Length > 0)
                rid = scalar.Value;
            else
                return false;

            // Первое вхождение — источник истины: Unity пишет один rid в одно поле
            if (!ridUsages.ContainsKey(rid))
                ridUsages[rid] = new RidUsage(holder, containerIndex);
            return true;
        }

        private static string ResolveRidPath(string rid, Dictionary<string, RidUsage> ridUsages,
            Dictionary<int, string> refRids, int depth)
        {
            // Вложенность SerializeReference в данных — единицы; 32 — защита от цикла rid
            if (depth > 32 || !ridUsages.TryGetValue(rid, out var usage))
                return null;
            if (usage.ContainerIndex == null)
                return usage.Path;
            if (!refRids.TryGetValue(usage.ContainerIndex.Value, out var parentRid))
                return null;

            var parent = ResolveRidPath(parentRid, ridUsages, refRids, depth + 1);
            return parent == null ? null : $"{parent}.{usage.Path}";
        }

        private Type ResolveRefType(string value)
        {
            if (_refTypes.TryGetValue(value, out var cached))
                return cached;

            Type type = null;
            var match = RefTypeRegex.Match(value);
            if (match.Success)
            {
                var className = match.Groups[1].Value.Trim().Replace('/', '+');
                var ns = match.Groups[2].Value.Trim();
                var asm = match.Groups[3].Value.Trim();
                var fullName = ns.Length == 0 ? className : $"{ns}.{className}";
                type = Type.GetType($"{fullName}, {asm}");
            }

            _refTypes[value] = type;
            return type;
        }

        private Type ScriptType(string scriptGuid)
        {
            if (string.IsNullOrEmpty(scriptGuid))
                return null;
            if (_scriptTypes.TryGetValue(scriptGuid, out var cached))
                return cached;

            var path = AssetDatabase.GUIDToAssetPath(scriptGuid);
            var script = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            var type = script != null ? script.GetClass() : null;
            _scriptTypes[scriptGuid] = type;
            return type;
        }

        #endregion

        #region Переопределения в экземпляре префаба

        private void ScanModifications(UnityYamlDocument doc, List<Scalar> scalars,
            List<UnityYamlReference> references, List<Found> result)
        {
            var modifications = new SortedDictionary<int, Modification>();
            foreach (var scalar in scalars)
            {
                var match = ModificationRegex.Match(scalar.Path);
                if (!match.Success)
                    continue;
                var modification = GetModification(modifications, int.Parse(match.Groups[1].Value));
                if (match.Groups[2].Value == "propertyPath")
                {
                    modification.PropertyPath = scalar.Value;
                    modification.Line = scalar.Line;
                }
                else if (match.Groups[2].Value == "value")
                    modification.Value = scalar.Value;
            }

            foreach (var reference in references)
            {
                if (reference.Document != doc)
                    continue;
                var match = ModificationRegex.Match(reference.Path);
                if (!match.Success || match.Groups[2].Value != "target")
                    continue;
                var modification = GetModification(modifications, int.Parse(match.Groups[1].Value));
                modification.TargetGuid = reference.Guid;
                modification.TargetFileId = reference.FileId;
            }

            foreach (var modification in modifications.Values)
            {
                if (modification.PropertyPath == null || !TrySplit(modification.PropertyPath, HostKey, out var parent) ||
                    parent.Length == 0)
                    continue;

                const string overrideNote = "переопределение в экземпляре префаба";
                var fieldPath = UnityYamlReader.FormatPropertyPath(parent);
                var isQueryTarget = IsQueryTarget(modification, parent);
                string note;
                if (isQueryTarget == true)
                    note = overrideNote;
                else if (isQueryTarget == null && _paths.IsKnownPath(fieldPath))
                    note = $"{overrideNote}; тип цели не определён — путь совпал с полем QueryTarget";
                else
                    continue;

                result.Add(new Found(null, fieldPath, modification.Value, modification.Line, note));
            }
        }

        private static Modification GetModification(SortedDictionary<int, Modification> modifications, int index)
        {
            if (!modifications.TryGetValue(index, out var modification))
                modifications[index] = modification = new Modification();
            return modification;
        }

        /// <summary>
        /// Поле по пути в объекте исходного префаба — <see cref="QueryTarget"/>? <c>null</c> — объект или поле
        /// не найдены (элемент массива, добавленный в экземпляре; ссылка вглубь вложенного префаба).
        /// </summary>
        private bool? IsQueryTarget(Modification modification, string propertyPath)
        {
            if (string.IsNullOrEmpty(modification.TargetGuid))
                return null;
            var target = SourceObject(modification.TargetGuid, modification.TargetFileId);
            if (target == null)
                return null;

            using var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyPath);
            if (property == null)
                return null;
            if (property.propertyType == SerializedPropertyType.ManagedReference)
                return property.managedReferenceFullTypename.EndsWith(" " + typeof(QueryTarget).FullName,
                    StringComparison.Ordinal);
            return property.type == nameof(QueryTarget);
        }

        private Object SourceObject(string guid, long fileId)
        {
            if (!_sourceObjects.TryGetValue(guid, out var objects))
            {
                objects = new Dictionary<long, Object>();
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (asset != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out _, out long id))
                            objects[id] = asset;
                _sourceObjects[guid] = objects;
            }

            return objects.TryGetValue(fileId, out var target) ? target : null;
        }

        #endregion

        #region Общее

        // Значение «method» или «host» — поле цели с путём-префиксом; остальное не нужно
        private static void Track(Dictionary<string, Target> targets, Scalar scalar)
        {
            var isMethod = TrySplit(scalar.Path, MethodKey, out var prefix);
            if (!isMethod && !TrySplit(scalar.Path, HostKey, out prefix))
                return;

            if (!targets.TryGetValue(prefix, out var target))
                targets[prefix] = target = new Target { Line = scalar.Line };
            if (!isMethod)
                target.Host = scalar.Value;
        }

        // «a.b.key» → «a.b»; «key» → «»
        private static bool TrySplit(string path, string key, out string prefix)
        {
            if (path == key)
            {
                prefix = string.Empty;
                return true;
            }

            if (path.EndsWith("." + key, StringComparison.Ordinal))
            {
                prefix = path.Substring(0, path.Length - key.Length - 1);
                return true;
            }

            prefix = null;
            return false;
        }

        private readonly struct Scalar
        {
            public readonly string Path;
            public readonly string Value;
            public readonly int Line;

            public Scalar(string path, string value, int line)
            {
                Path = path;
                Value = value;
                Line = line;
            }
        }

        // Цель, найденная в документе; владелец подписывается потом — только у документов с находками
        private readonly struct Found
        {
            public readonly string ReferenceType;
            public readonly string Path;
            public readonly string Host;
            public readonly int Line;
            public readonly string Note;

            public Found(string referenceType, string path, string host, int line, string note)
            {
                ReferenceType = referenceType;
                Path = path;
                Host = host;
                Line = line;
                Note = note;
            }
        }

        private sealed class Target
        {
            public int Line;
            public string Host;
        }

        private sealed class RidUsage
        {
            public readonly string Path;
            public readonly int? ContainerIndex;

            public RidUsage(string path, int? containerIndex)
            {
                Path = path;
                ContainerIndex = containerIndex;
            }
        }

        private sealed class Modification
        {
            public string PropertyPath;
            public string Value;
            public int Line;
            public string TargetGuid;
            public long TargetFileId;
        }

        #endregion
    }
}
