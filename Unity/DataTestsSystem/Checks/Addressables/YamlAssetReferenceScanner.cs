using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Vortex.Unity.DataTestsSystem.Checks.Addressables
{
    /// <summary>
    /// Поиск ссылок <c>AssetReference</c> в тексте Unity YAML (префаб, ассет, сцена) без загрузки объектов.
    /// </summary>
    /// <remarks>
    /// Поддерживаемые формы:
    /// <list type="bullet">
    /// <item>поле <c>AssetReference</c> в компоненте или ScriptableObject, в том числе в массивах и структурах
    /// (<c>field.m_AssetGUID</c>);</item>
    /// <item>ссылка внутри объекта <c>[SerializeReference]</c> (<c>references.RefIds[i].data...</c>); путь
    /// восстанавливается до поля, которое держит <c>rid</c>;</item>
    /// <item>переопределение в экземпляре префаба (<c>m_Modifications</c>: <c>propertyPath ...m_AssetGUID</c>
    /// + <c>value</c>).</item>
    /// </list>
    /// Разбор опирается на отступы блочного YAML, которым пишет Unity. Не распознанный до конца фрагмент
    /// возвращается с <see cref="AssetReferenceOccurrence.Malformed"/>, а не пропускается.
    /// </remarks>
    internal static class YamlAssetReferenceScanner
    {
        private const string GuidKey = "m_AssetGUID";
        private const string RefIdsPrefix = "references.RefIds[";

        private const int ClassGameObject = 1;
        private const int ClassMonoBehaviour = 114;
        private const int ClassPrefabInstance = 1001;

        private static readonly Regex HeaderRegex = new(@"^--- !u!(\d+) &(-?\d+)", RegexOptions.Compiled);
        private static readonly Regex KeyRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
        private static readonly Regex FileIdRegex = new(@"fileID:\s*(-?\d+)", RegexOptions.Compiled);
        private static readonly Regex GuidRegex = new(@"guid:\s*([0-9a-fA-F]{32})", RegexOptions.Compiled);
        private static readonly Regex InlineRidRegex = new(@"^\{rid:\s*(-?\d+)\}$", RegexOptions.Compiled);
        private static readonly Regex ClassRegex = new(@"class:\s*'?([^',}]*)'?", RegexOptions.Compiled);
        private static readonly Regex HexGuidRegex = new(@"^[0-9a-fA-F]{32}$", RegexOptions.Compiled);
        private static readonly Regex RefIdsItemRegex = new(@"^references\.RefIds\[\d+\]$", RegexOptions.Compiled);

        /// <summary>Файл в текстовой сериализации Unity (начинается с <c>%YAML</c>).</summary>
        public static bool IsTextYaml(string text) => text.StartsWith("%YAML", StringComparison.Ordinal);

        /// <summary>
        /// Все ссылки в файле. Текст должен быть текстовым YAML (<see cref="IsTextYaml"/>).
        /// </summary>
        /// <param name="assetPath">Путь файла — для подписей.</param>
        /// <param name="text">Содержимое файла.</param>
        /// <param name="scriptNames">Кэш «GUID скрипта → имя класса», общий для прогона.</param>
        public static List<AssetReferenceOccurrence> Scan(string assetPath, string text,
            Dictionary<string, string> scriptNames)
        {
            var result = new List<AssetReferenceOccurrence>();
            if (text.IndexOf(GuidKey, StringComparison.Ordinal) < 0)
                return result;

            var documents = ParseDocuments(text);
            var gameObjectNames = new Dictionary<long, string>();
            foreach (var doc in documents)
                if (doc.ClassId == ClassGameObject && doc.Name != null)
                    gameObjectNames[doc.FileId] = doc.Name;

            foreach (var doc in documents)
                Emit(assetPath, doc, gameObjectNames, scriptNames, result);

            return result;
        }

        #region Parsing

        private sealed class RawReference
        {
            public string Path;
            public string Guid;
            public string ContainerRid;
            public bool Malformed;
            public string Note;
        }

        private sealed class RidUsage
        {
            public string Path;
            public string ContainerRid;
        }

        private sealed class Document
        {
            public int ClassId;
            public long FileId;
            public bool Stripped;
            public string Name;
            public long GameObjectId;
            public string ScriptGuid;
            public string EditorClassIdentifier;
            public string SourcePrefabGuid;
            public readonly List<RawReference> References = new();
            public readonly Dictionary<string, string> RefTypes = new();
            public readonly Dictionary<string, RidUsage> RidUsages = new();
        }

        private struct Node
        {
            public int Indent;
            public string Key;
            public bool IsItem;
            public int Index;
        }

        private static List<Document> ParseDocuments(string text)
        {
            var documents = new List<Document>();
            var lines = text.Split('\n');
            var i = 0;
            while (i < lines.Length)
            {
                var header = HeaderRegex.Match(lines[i]);
                if (!header.Success)
                {
                    i++;
                    continue;
                }

                var doc = new Document
                {
                    ClassId = int.Parse(header.Groups[1].Value),
                    FileId = long.Parse(header.Groups[2].Value),
                    Stripped = lines[i].TrimEnd('\r').EndsWith(" stripped", StringComparison.Ordinal)
                };
                documents.Add(doc);

                var start = ++i;
                while (i < lines.Length && !lines[i].StartsWith("--- ", StringComparison.Ordinal))
                    i++;
                if (!doc.Stripped)
                    ParseBody(doc, lines, start, i);
            }

            return documents;
        }

        private static void ParseBody(Document doc, string[] lines, int start, int end)
        {
            var stack = new List<Node>();
            string currentRefRid = null;

            // Текущий элемент m_Modifications.
            string modTarget = null;
            string modPath = null;

            for (var l = start; l < end; l++)
            {
                var line = lines[l].TrimEnd('\r');
                if (line.Length == 0)
                    continue;

                var indent = 0;
                while (indent < line.Length && line[indent] == ' ')
                    indent++;
                var content = line.Substring(indent);

                if (content == "-" || content.StartsWith("- ", StringComparison.Ordinal))
                {
                    while (stack.Count > 0 && stack[^1].Indent > indent)
                        stack.RemoveAt(stack.Count - 1);
                    var index = 0;
                    if (stack.Count > 0 && stack[^1].IsItem && stack[^1].Indent == indent)
                    {
                        index = stack[^1].Index + 1;
                        stack.RemoveAt(stack.Count - 1);
                    }

                    stack.Add(new Node { Indent = indent, IsItem = true, Index = index });
                    content = content.Length > 2 ? content.Substring(2) : string.Empty;
                    indent += 2;
                }
                else
                {
                    while (stack.Count > 0 && stack[^1].Indent >= indent)
                        stack.RemoveAt(stack.Count - 1);
                }

                var colon = content.IndexOf(':');
                if (colon <= 0)
                    continue;
                var key = content.Substring(0, colon);
                if (!KeyRegex.IsMatch(key) || (colon + 1 < content.Length && content[colon + 1] != ' '))
                    continue;
                var value = colon + 1 < content.Length ? content.Substring(colon + 1).Trim() : string.Empty;

                stack.Add(new Node { Indent = indent, Key = key });

                // stack[0] — тип документа («MonoBehaviour:»), прямые поля имеют глубину 2.
                if (stack.Count == 2)
                    ReadTopLevelField(doc, key, value);

                switch (key)
                {
                    case GuidKey:
                        AddReference(doc, BuildPath(stack), value, currentRefRid);
                        break;
                    case "rid":
                    {
                        var path = BuildPath(stack);
                        if (RefIdsItemRegex.IsMatch(TrimLastSegment(path)))
                            currentRefRid = value;
                        else
                            AddRidUsage(doc, path, value, currentRefRid);
                        break;
                    }
                    case "type" when currentRefRid != null:
                    {
                        if (RefIdsItemRegex.IsMatch(TrimLastSegment(BuildPath(stack))))
                        {
                            var match = ClassRegex.Match(value);
                            doc.RefTypes[currentRefRid] = match.Success ? FormatClassName(match.Groups[1].Value) : value;
                        }

                        break;
                    }
                    case "target" when IsInModifications(stack):
                        if (modPath != null)
                            AddMalformedModification(doc, modPath, modTarget, "нет значения value");
                        modTarget = value;
                        modPath = null;
                        break;
                    case "propertyPath" when IsInModifications(stack):
                        modPath = value == GuidKey || value.EndsWith("." + GuidKey, StringComparison.Ordinal)
                            ? value
                            : null;
                        break;
                    case "value" when modPath != null && IsInModifications(stack):
                        AddModification(doc, modPath, value, modTarget);
                        modPath = null;
                        break;
                }

                var inlineRid = InlineRidRegex.Match(value);
                if (inlineRid.Success)
                    AddRidUsage(doc, BuildPath(stack), inlineRid.Groups[1].Value, currentRefRid);
            }

            if (modPath != null)
                AddMalformedModification(doc, modPath, modTarget, "нет значения value");
        }

        private static void ReadTopLevelField(Document doc, string key, string value)
        {
            switch (key)
            {
                case "m_Name":
                    doc.Name = value;
                    break;
                case "m_GameObject":
                {
                    var match = FileIdRegex.Match(value);
                    if (match.Success)
                        doc.GameObjectId = long.Parse(match.Groups[1].Value);
                    break;
                }
                case "m_Script":
                {
                    var match = GuidRegex.Match(value);
                    if (match.Success)
                        doc.ScriptGuid = match.Groups[1].Value;
                    break;
                }
                case "m_EditorClassIdentifier":
                    doc.EditorClassIdentifier = value;
                    break;
                case "m_SourcePrefab":
                {
                    var match = GuidRegex.Match(value);
                    if (match.Success)
                        doc.SourcePrefabGuid = match.Groups[1].Value;
                    break;
                }
            }
        }

        private static void AddReference(Document doc, string guidPath, string guid, string containerRid)
        {
            var path = TrimLastSegment(guidPath);
            var malformed = guid.Length > 0 && !HexGuidRegex.IsMatch(guid);
            if (containerRid != null)
            {
                // Путь внутри объекта SerializeReference: references.RefIds[i].data.<path>;
                // «...].data» без хвоста — сам объект и есть AssetReference.
                var dataIndex = path.IndexOf("].data.", StringComparison.Ordinal);
                if (path.StartsWith(RefIdsPrefix, StringComparison.Ordinal) && dataIndex > 0)
                    path = path.Substring(dataIndex + "].data.".Length);
                else if (path.StartsWith(RefIdsPrefix, StringComparison.Ordinal) &&
                         path.EndsWith("].data", StringComparison.Ordinal))
                    path = string.Empty;
                else
                    containerRid = null;
            }

            doc.References.Add(new RawReference
            {
                Path = path,
                Guid = guid,
                ContainerRid = containerRid,
                Malformed = malformed,
                Note = malformed ? "m_AssetGUID не похож на GUID" : null
            });
        }

        private static void AddRidUsage(Document doc, string ridPath, string rid, string containerRid)
        {
            // Блочная форма «field:\n  rid: N» — владелец «field»; встроенная «field: {rid: N}» — сразу «field».
            var path = ridPath.EndsWith(".rid", StringComparison.Ordinal) ? TrimLastSegment(ridPath) : ridPath;
            if (containerRid != null)
            {
                var dataIndex = path.IndexOf("].data.", StringComparison.Ordinal);
                if (path.StartsWith(RefIdsPrefix, StringComparison.Ordinal) && dataIndex > 0)
                    path = path.Substring(dataIndex + "].data.".Length);
                else
                    containerRid = null;
            }

            // Первое вхождение — источник истины: Unity пишет один rid в одно поле.
            if (!doc.RidUsages.ContainsKey(rid))
                doc.RidUsages[rid] = new RidUsage { Path = path, ContainerRid = containerRid };
        }

        private static void AddModification(Document doc, string propertyPath, string guid, string target)
        {
            var malformed = guid.Length > 0 && !HexGuidRegex.IsMatch(guid);
            doc.References.Add(new RawReference
            {
                Path = FormatUnityPropertyPath(TrimLastSegment(propertyPath)),
                Guid = guid,
                Malformed = malformed,
                Note = JoinNote(ModificationNote(target), malformed ? "value не похож на GUID" : null)
            });
        }

        private static void AddMalformedModification(Document doc, string propertyPath, string target, string reason)
        {
            doc.References.Add(new RawReference
            {
                Path = FormatUnityPropertyPath(TrimLastSegment(propertyPath)),
                Guid = string.Empty,
                Malformed = true,
                Note = JoinNote(ModificationNote(target), reason)
            });
        }

        private static bool IsInModifications(List<Node> stack)
        {
            foreach (var node in stack)
                if (node.Key == "m_Modifications")
                    return true;
            return false;
        }

        /// <summary>Путь из ключей стека, включая текущий ключ; без типа документа (<c>stack[0]</c>).</summary>
        private static string BuildPath(List<Node> stack)
        {
            var sb = new StringBuilder();
            for (var i = 1; i < stack.Count; i++)
            {
                var node = stack[i];
                if (node.IsItem)
                {
                    sb.Append('[').Append(node.Index).Append(']');
                    continue;
                }

                if (sb.Length > 0)
                    sb.Append('.');
                sb.Append(node.Key);
            }

            return sb.ToString();
        }

        #endregion

        #region Emit

        private static void Emit(string assetPath, Document doc, Dictionary<long, string> gameObjectNames,
            Dictionary<string, string> scriptNames, List<AssetReferenceOccurrence> result)
        {
            if (doc.References.Count == 0)
                return;

            var owner = OwnerLabel(doc, gameObjectNames, scriptNames, out var ownerKey);
            foreach (var reference in doc.References)
            {
                var path = reference.Path;
                var label = owner;
                var malformed = reference.Malformed;
                var note = reference.Note;

                if (reference.ContainerRid != null)
                {
                    doc.RefTypes.TryGetValue(reference.ContainerRid, out var refType);
                    label = $"{owner} → {refType ?? "SerializeReference"}";

                    var fieldPath = ResolveRidPath(doc, reference.ContainerRid, 0);
                    if (fieldPath == null)
                    {
                        malformed = true;
                        note = JoinNote(note, $"не найдено поле с rid {reference.ContainerRid}");
                        fieldPath = $"rid {reference.ContainerRid}";
                    }

                    path = path.Length > 0 ? $"{fieldPath}.{path}" : fieldPath;
                }

                result.Add(new AssetReferenceOccurrence(assetPath, doc.FileId, label, ownerKey, path, reference.Guid,
                    malformed, note));
            }
        }

        private static string ResolveRidPath(Document doc, string rid, int depth)
        {
            // Глубина вложенности SerializeReference в реальных данных единицы; 32 — защита от цикла rid.
            if (depth > 32 || !doc.RidUsages.TryGetValue(rid, out var usage))
                return null;
            if (usage.ContainerRid == null)
                return usage.Path;

            var parent = ResolveRidPath(doc, usage.ContainerRid, depth + 1);
            return parent == null ? null : $"{parent}.{usage.Path}";
        }

        /// <param name="ownerKey">Ключ для поиска: имя типа, для экземпляра префаба — имя исходного префаба.</param>
        private static string OwnerLabel(Document doc, Dictionary<long, string> gameObjectNames,
            Dictionary<string, string> scriptNames, out string ownerKey)
        {
            if (doc.ClassId == ClassPrefabInstance)
            {
                ownerKey = AssetName(doc.SourcePrefabGuid);
                return $"Экземпляр префаба {ownerKey}";
            }

            var typeName = doc.ClassId == ClassMonoBehaviour ? ScriptTypeName(doc, scriptNames) : $"class {doc.ClassId}";
            ownerKey = typeName;
            if (doc.GameObjectId != 0)
            {
                var goName = gameObjectNames.TryGetValue(doc.GameObjectId, out var name) ? name : "?";
                return $"{typeName} @ {goName}";
            }

            return string.IsNullOrEmpty(doc.Name) ? typeName : $"{typeName} «{doc.Name}»";
        }

        private static string ScriptTypeName(Document doc, Dictionary<string, string> scriptNames)
        {
            // Формат Unity 6: «assembly::Namespace.Type».
            var identifier = doc.EditorClassIdentifier;
            if (!string.IsNullOrEmpty(identifier))
            {
                var sep = identifier.IndexOf("::", StringComparison.Ordinal);
                var fullName = sep >= 0 ? identifier.Substring(sep + 2) : identifier;
                if (fullName.Length > 0)
                    return FormatClassName(fullName);
            }

            if (string.IsNullOrEmpty(doc.ScriptGuid))
                return "MonoBehaviour";

            if (scriptNames.TryGetValue(doc.ScriptGuid, out var cached))
                return cached;

            var scriptPath = AssetDatabase.GUIDToAssetPath(doc.ScriptGuid);
            var script = string.IsNullOrEmpty(scriptPath) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            var resolved = script != null && script.GetClass() != null
                ? script.GetClass().Name
                : string.IsNullOrEmpty(scriptPath) ? $"Missing script {doc.ScriptGuid}" : Path.GetFileNameWithoutExtension(scriptPath);
            scriptNames[doc.ScriptGuid] = resolved;
            return resolved;
        }

        #endregion

        #region Formatting

        private static string AssetName(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return "?";
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? guid : Path.GetFileNameWithoutExtension(path);
        }

        private static string ModificationNote(string target)
        {
            if (string.IsNullOrEmpty(target))
                return "переопределение в экземпляре префаба";
            var match = FileIdRegex.Match(target);
            return match.Success
                ? $"переопределение в экземпляре префаба, объект источника fileID {match.Groups[1].Value}"
                : "переопределение в экземпляре префаба";
        }

        private static string JoinNote(string a, string b)
        {
            if (string.IsNullOrEmpty(a))
                return b;
            return string.IsNullOrEmpty(b) ? a : $"{a}; {b}";
        }

        /// <summary>«Ns.Type`1[[Arg, Asm]]» → «Type&lt;Arg&gt;».</summary>
        private static string FormatClassName(string fullName)
        {
            var name = fullName.Trim();
            var tick = name.IndexOf('`');
            string generic = null;
            if (tick >= 0)
            {
                var open = name.IndexOf("[[", tick, StringComparison.Ordinal);
                if (open >= 0)
                {
                    var arg = name.Substring(open + 2);
                    var comma = arg.IndexOf(',');
                    arg = comma >= 0 ? arg.Substring(0, comma) : arg.TrimEnd(']');
                    generic = ShortName(arg);
                }

                name = name.Substring(0, tick);
            }

            name = ShortName(name);
            return generic == null ? name : $"{name}<{generic}>";
        }

        private static string ShortName(string fullName)
        {
            var dot = fullName.LastIndexOf('.');
            return dot >= 0 ? fullName.Substring(dot + 1) : fullName;
        }

        /// <summary>«list.Array.data[0].field» → «list[0].field».</summary>
        private static string FormatUnityPropertyPath(string path) => path.Replace(".Array.data[", "[");

        private static string TrimLastSegment(string path)
        {
            var dot = path.LastIndexOf('.');
            return dot >= 0 ? path.Substring(0, dot) : string.Empty;
        }

        #endregion
    }
}
