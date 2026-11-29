using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Vortex.Unity.DataTestsSystem.Yaml
{
    /// <summary>
    /// YAML-документ Unity (объект внутри .prefab/.unity/.asset): заголовок и прямые поля, нужные для подписи.
    /// </summary>
    public sealed class UnityYamlDocument
    {
        /// <summary>Class ID Unity (1 — GameObject, 114 — MonoBehaviour, 1001 — PrefabInstance…).</summary>
        public int ClassId { get; internal set; }

        /// <summary>fileID документа.</summary>
        public long FileId { get; internal set; }

        /// <summary>Заглушка вложенного префаба (<c>stripped</c>): тело не разбирается.</summary>
        public bool Stripped { get; internal set; }

        /// <summary>Тип документа — первая строка тела («MonoBehaviour», «GameObject»…).</summary>
        public string TypeName { get; internal set; }

        /// <summary><c>m_Name</c>; null — нет.</summary>
        public string Name { get; internal set; }

        /// <summary>fileID <c>m_GameObject</c>; 0 — не компонент.</summary>
        public long GameObjectId { get; internal set; }

        /// <summary>GUID <c>m_Script</c>; null — нет.</summary>
        public string ScriptGuid { get; internal set; }

        /// <summary>fileID <c>m_Script</c> (11500000 — скрипт-файл; иное — класс в DLL).</summary>
        public long ScriptFileId { get; internal set; }

        /// <summary><c>m_EditorClassIdentifier</c> (Unity 6: «сборка::Namespace.Type»); null — нет.</summary>
        public string EditorClassIdentifier { get; internal set; }

        /// <summary>GUID <c>m_SourcePrefab</c> экземпляра префаба; null — нет.</summary>
        public string SourcePrefabGuid { get; internal set; }
    }

    /// <summary>
    /// Ссылка на объект в YAML: <c>{fileID: N, guid: G, type: T}</c> с местом, где она записана.
    /// </summary>
    public readonly struct UnityYamlReference
    {
        /// <summary>Документ-владелец.</summary>
        public UnityYamlDocument Document { get; }

        /// <summary>Путь поля внутри документа (<c>list[0].field</c>).</summary>
        public string Path { get; }

        /// <summary>fileID объекта в целевом файле.</summary>
        public long FileId { get; }

        /// <summary>GUID целевого файла.</summary>
        public string Guid { get; }

        /// <summary>Тип ссылки (2 — ассет, 3 — ассет со скриптом/импортированный).</summary>
        public int Type { get; }

        /// <summary>Номер строки в файле (с 1).</summary>
        public int Line { get; }

        public UnityYamlReference(UnityYamlDocument document, string path, long fileId, string guid, int type, int line)
        {
            Document = document;
            Path = path;
            FileId = fileId;
            Guid = guid;
            Type = type;
            Line = line;
        }
    }

    /// <summary>
    /// Разбор текстового YAML Unity без загрузки объектов: документы, их прямые поля и все ссылки
    /// <c>{fileID, guid, type}</c> (в полях, списках, переопределениях префабов). Путь поля восстанавливается
    /// по отступам блочного YAML, которым пишет Unity.
    /// </summary>
    public static class UnityYamlReader
    {
        /// <summary>Class ID GameObject.</summary>
        public const int ClassGameObject = 1;

        /// <summary>Class ID MonoBehaviour.</summary>
        public const int ClassMonoBehaviour = 114;

        /// <summary>Class ID PrefabInstance.</summary>
        public const int ClassPrefabInstance = 1001;

        private static readonly Regex HeaderRegex = new(@"^--- !u!(\d+) &(-?\d+)", RegexOptions.Compiled);
        private static readonly Regex KeyRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
        private static readonly Regex FileIdRegex = new(@"fileID:\s*(-?\d+)", RegexOptions.Compiled);
        private static readonly Regex GuidRegex = new(@"guid:\s*([0-9a-fA-F]{32})", RegexOptions.Compiled);

        private static readonly Regex ReferenceRegex =
            new(@"\{fileID:\s*(-?\d+),\s*guid:\s*([^,}\s]*),\s*type:\s*(\d+)\}", RegexOptions.Compiled);

        /// <summary>Файл в текстовой сериализации Unity (начинается с <c>%YAML</c>).</summary>
        public static bool IsTextYaml(string text) => text.StartsWith("%YAML", StringComparison.Ordinal);

        /// <summary>
        /// Скалярное значение в YAML: документ, путь поля (<c>list[0].field</c>, элемент списка строк —
        /// <c>list[0]</c>), значение без кавычек, номер строки (с 1).
        /// </summary>
        public delegate void ScalarHandler(UnityYamlDocument document, string path, string value, int line);

        /// <summary>
        /// Разобрать файл: документы и ссылки с GUID. Ссылки с <c>fileID: 0</c> без GUID (пустые) не возвращаются.
        /// </summary>
        /// <param name="text">Текст файла.</param>
        /// <param name="references">Сюда добавляются ссылки <c>{fileID, guid, type}</c>.</param>
        /// <param name="onScalar">Вызывается на каждое непустое скалярное значение (кроме ссылок); null — не нужно.</param>
        public static List<UnityYamlDocument> Read(string text, List<UnityYamlReference> references,
            ScalarHandler onScalar = null)
        {
            var documents = new List<UnityYamlDocument>();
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

                var doc = new UnityYamlDocument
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
                    ParseBody(doc, lines, start, i, references, onScalar);
            }

            return documents;
        }

        /// <summary>
        /// Подпись владельца документа и ключ для поиска (имя типа; для экземпляра префаба — имя префаба).
        /// </summary>
        /// <param name="gameObjectNames">Имена GameObject файла по fileID (<see cref="GameObjectNames"/>).</param>
        /// <param name="scriptNames">Кэш «GUID скрипта → имя класса», общий для прогона.</param>
        public static string OwnerLabel(UnityYamlDocument doc, IReadOnlyDictionary<long, string> gameObjectNames,
            Dictionary<string, string> scriptNames, out string ownerKey)
        {
            if (doc.ClassId == ClassPrefabInstance)
            {
                ownerKey = AssetName(doc.SourcePrefabGuid);
                return $"Экземпляр префаба {ownerKey}";
            }

            var typeName = doc.ClassId == ClassMonoBehaviour ? ScriptTypeName(doc, scriptNames) : doc.TypeName;
            ownerKey = typeName;
            if (doc.GameObjectId != 0)
            {
                var goName = gameObjectNames.TryGetValue(doc.GameObjectId, out var name) ? name : "?";
                return $"{typeName} @ {goName}";
            }

            return string.IsNullOrEmpty(doc.Name) ? typeName : $"{typeName} «{doc.Name}»";
        }

        /// <summary>Имена GameObject файла по fileID.</summary>
        public static Dictionary<long, string> GameObjectNames(IEnumerable<UnityYamlDocument> documents)
        {
            var result = new Dictionary<long, string>();
            foreach (var doc in documents)
                if (doc.ClassId == ClassGameObject && doc.Name != null)
                    result[doc.FileId] = doc.Name;
            return result;
        }

        /// <summary>«list.Array.data[0].field» → «list[0].field».</summary>
        public static string FormatPropertyPath(string path) => path.Replace(".Array.data[", "[");

        #region Parsing

        private struct Node
        {
            public int Indent;
            public string Key;
            public bool IsItem;
            public int Index;
        }

        private static void ParseBody(UnityYamlDocument doc, string[] lines, int start, int end,
            List<UnityYamlReference> references, ScalarHandler onScalar)
        {
            var stack = new List<Node>();
            var first = true;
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

                    // Элемент-ссылка списка: «- {fileID: …, guid: …, type: …}»; пустая ссылка «- {fileID: 0}» —
                    // скалярное значение.
                    if (content.StartsWith("{", StringComparison.Ordinal))
                    {
                        if (content.IndexOf("guid:", StringComparison.Ordinal) >= 0)
                            AddReferences(doc, BuildPath(stack), content, l + 1, references);
                        else
                            onScalar?.Invoke(doc, BuildPath(stack), content.Trim(), l + 1);
                        continue;
                    }

                    // Скалярный элемент списка: «- значение» (без «ключ:»).
                    if (onScalar != null && content.Length > 0 && !IsKeyLine(content))
                    {
                        onScalar(doc, BuildPath(stack), Unquote(content.Trim()), l + 1);
                        continue;
                    }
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
                if (first)
                {
                    doc.TypeName = key;
                    first = false;
                }

                // stack[0] — тип документа, прямые поля имеют глубину 2.
                if (stack.Count == 2)
                    ReadTopLevelField(doc, key, value);

                if (value.IndexOf("guid:", StringComparison.Ordinal) >= 0)
                    AddReferences(doc, BuildPath(stack), value, l + 1, references);
                else if (onScalar != null && value.Length > 0 && value != "[]" && value != "{}")
                    onScalar(doc, BuildPath(stack), Unquote(value), l + 1);
            }
        }

        private static bool IsKeyLine(string content)
        {
            var colon = content.IndexOf(':');
            return colon > 0 && KeyRegex.IsMatch(content.Substring(0, colon)) &&
                   (colon + 1 == content.Length || content[colon + 1] == ' ');
        }

        /// <summary>Снять кавычки однострочного YAML-скаляра: <c>'a''b'</c> → <c>a'b</c>, <c>"a\"b"</c> → <c>a"b</c>.</summary>
        private static string Unquote(string value)
        {
            if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
                return value.Substring(1, value.Length - 2).Replace("''", "'");
            if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                return UnescapeDoubleQuoted(value.Substring(1, value.Length - 2));
            return value;
        }

        /// <summary>
        /// Escape-последовательности двойных кавычек YAML 1.1: <c>\0 \a \b \t \n \v \f \r \e \" \/ \\ \N \_ \L \P</c>,
        /// пробел, <c>\xXX</c>, <c>\uXXXX</c>, <c>\UXXXXXXXX</c>. Неизвестная последовательность остаётся как есть.
        /// </summary>
        private static string UnescapeDoubleQuoted(string text)
        {
            if (text.IndexOf('\\') < 0)
                return text;

            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c != '\\' || i + 1 >= text.Length)
                {
                    sb.Append(c);
                    continue;
                }

                var e = text[++i];
                switch (e)
                {
                    case '0': sb.Append('\0'); break;
                    case 'a': sb.Append('\a'); break;
                    case 'b': sb.Append('\b'); break;
                    case 't': case '\t': sb.Append('\t'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'v': sb.Append('\v'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'e': sb.Append('\u001B'); break;
                    case ' ': sb.Append(' '); break;
                    case '"': sb.Append('"'); break;
                    case '/': sb.Append('/'); break;
                    case '\\': sb.Append('\\'); break;
                    case 'N': sb.Append('\u0085'); break;
                    case '_': sb.Append((char)0x00A0); break;
                    case 'L': sb.Append((char)0x2028); break;
                    case 'P': sb.Append((char)0x2029); break;
                    case 'x' when TryHex(text, i + 1, 2, out var x):
                        sb.Append(char.ConvertFromUtf32(x));
                        i += 2;
                        break;
                    case 'u' when TryHex(text, i + 1, 4, out var u):
                        sb.Append((char)u);
                        i += 4;
                        break;
                    case 'U' when TryHex(text, i + 1, 8, out var big) && big <= 0x10FFFF:
                        sb.Append(char.ConvertFromUtf32(big));
                        i += 8;
                        break;
                    default:
                        sb.Append('\\').Append(e);
                        break;
                }
            }

            return sb.ToString();
        }

        private static bool TryHex(string text, int start, int length, out int value)
        {
            value = 0;
            if (start + length > text.Length)
                return false;
            return int.TryParse(text.Substring(start, length), System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        private static void AddReferences(UnityYamlDocument doc, string path, string text, int line,
            List<UnityYamlReference> references)
        {
            foreach (Match match in ReferenceRegex.Matches(text))
            {
                var guid = match.Groups[2].Value;
                if (guid.Length == 0)
                    continue;
                references.Add(new UnityYamlReference(doc, path, long.Parse(match.Groups[1].Value), guid,
                    int.Parse(match.Groups[3].Value), line));
            }
        }

        private static void ReadTopLevelField(UnityYamlDocument doc, string key, string value)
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
                    var guid = GuidRegex.Match(value);
                    if (guid.Success)
                        doc.ScriptGuid = guid.Groups[1].Value;
                    var fileId = FileIdRegex.Match(value);
                    if (fileId.Success)
                        doc.ScriptFileId = long.Parse(fileId.Groups[1].Value);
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

        /// <summary>Путь из ключей стека, включая текущий; без типа документа (<c>stack[0]</c>).</summary>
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

        #region Names

        private static string ScriptTypeName(UnityYamlDocument doc, Dictionary<string, string> scriptNames)
        {
            var identifier = doc.EditorClassIdentifier;
            if (!string.IsNullOrEmpty(identifier))
            {
                var sep = identifier.IndexOf("::", StringComparison.Ordinal);
                var fullName = sep >= 0 ? identifier.Substring(sep + 2) : identifier;
                if (fullName.Length > 0)
                    return ShortName(fullName);
            }

            if (string.IsNullOrEmpty(doc.ScriptGuid))
                return "MonoBehaviour";
            if (scriptNames.TryGetValue(doc.ScriptGuid, out var cached))
                return cached;

            var scriptPath = AssetDatabase.GUIDToAssetPath(doc.ScriptGuid);
            var script = string.IsNullOrEmpty(scriptPath) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            var resolved = script != null && script.GetClass() != null
                ? script.GetClass().Name
                : string.IsNullOrEmpty(scriptPath)
                    ? "Missing Script"
                    : Path.GetFileNameWithoutExtension(scriptPath);
            scriptNames[doc.ScriptGuid] = resolved;
            return resolved;
        }

        private static string AssetName(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return "?";
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? guid : Path.GetFileNameWithoutExtension(path);
        }

        private static string ShortName(string fullName)
        {
            var tick = fullName.IndexOf('`');
            var name = tick >= 0 ? fullName.Substring(0, tick) : fullName;
            var dot = name.LastIndexOf('.');
            return dot >= 0 ? name.Substring(dot + 1) : name;
        }

        #endregion
    }
}
