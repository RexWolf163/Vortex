using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Naninovel;
using Naninovel.Parsing;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.NaniExtensions.SaveSystem.Editor.DataTests
{
    /// <summary>
    /// «Исправить» для <see cref="NaniSaveScriptCheck"/>: новый ключ у ВСЕХ вхождений повторяющегося ключа (и у пустой
    /// метки). Если оставить старый ключ одному вхождению, сейв, сделанный на другом, продолжился бы с него; смена
    /// всех даёт только откат старых сейвов к прежнему поведению.
    /// </summary>
    /// <remarks>
    /// Правка — точечная, в тексте строк находок: окончания строк и BOM сохраняются; один файл — одна запись и один
    /// синхронный импорт (повторный импорт того же файла запустил бы вторую отложенную выдачу id по старому тексту).
    /// Дубль <c>|#id|</c>: токен удаляется, новый id выдаёт сам Naninovel при импорте (стабильная идентификация).
    /// Метка: значение <c>SAVE</c> в <c>meta:</c> заменяется новым ключом (8 hex). Файл пропускается с причиной, если
    /// на строке находки нет ожидаемого (файл правили после прогона) или правка неоднозначна. Группа ключа, где есть
    /// подтверждённое отклонение, пропускается целиком.
    /// </remarks>
    internal static class NaniSaveScriptFixer
    {
        internal const string DescribeIds =
            "У всех вхождений повторяющегося стабильного id в сценарии удаляется токен |#id|, сценарий " +
            "переимпортируется — новые id выдаёт Naninovel (появятся после импорта/Refresh).\n\n" +
            "Перевод и озвучка, привязанные к старому id, у этих строк пропадут; позиция сейвов на этих строках " +
            "не подтвердится — загрузка пойдёт по-старому (сценарий с начала). Правятся файлы .nani и ревизии " +
            "Naninovel.\n\nПропускаются ключи с подтверждёнными отклонениями, ключи со ссылками &id и файлы, " +
            "изменённые после прогона.";

        internal const string DescribeLabels =
            "Каждое вхождение повторяющейся метки meta:SAVE и каждая пустая метка получает новый уникальный ключ " +
            "(8 hex).\n\nПозиция сейвов на этих строках не подтвердится — загрузка пойдёт по-старому (сценарий с " +
            "начала). Правятся файлы .nani; если метки приходят из таблиц импортёра — поправьте и таблицу.\n\n" +
            "Пропускаются ключи с подтверждёнными отклонениями и файлы, изменённые после прогона или с " +
            "неоднозначным meta: на строке.";

        private static readonly byte[] Bom = { 0xEF, 0xBB, 0xBF };

        /// <summary>Включена стабильная идентификация текста Naninovel — без неё удалённый id не будет выдан заново</summary>
        internal static bool StableIdentificationEnabled =>
            Configuration.GetOrDefault<ScriptsConfiguration>().StableIdentification;

        internal static string Fix(string categoryId, IReadOnlyList<CheckFinding> findings,
            IReadOnlyList<CheckFinding> ignored, ICheckProgress progress)
        {
            var isIds = categoryId == NaniSaveScriptCheck.CategoryDupId;
            if (isIds && !StableIdentificationEnabled)
                return "Не исправлено: стабильная идентификация текста Naninovel выключена — новые id не будут выданы.";

            var ignoredGroups = new HashSet<string>(ignored.Where(f => f.CategoryId == categoryId).Select(GroupKey),
                StringComparer.Ordinal);
            var skipped = new List<string>();
            var byFile = new SortedDictionary<string, List<CheckFinding>>(StringComparer.Ordinal);
            foreach (var finding in findings.Where(f => f.CategoryId == categoryId))
            {
                if (ignoredGroups.Contains(GroupKey(finding)))
                {
                    skipped.Add($"{finding.Location.AssetPath}: «{finding.Location.PropertyPath}» — есть подтверждённые отклонения");
                    continue;
                }

                if (!byFile.TryGetValue(finding.Location.AssetPath, out var list))
                    byFile[finding.Location.AssetPath] = list = new List<CheckFinding>();
                list.Add(finding);
            }

            int files = 0, keys = 0, failed = 0, i = 0;
            foreach (var pair in byFile)
            {
                if (progress.Report(pair.Key, (float)i++ / byFile.Count))
                    throw new OperationCanceledException();

                try
                {
                    var changed = isIds
                        ? FixIds(pair.Key, pair.Value, skipped)
                        : FixLabels(pair.Key, pair.Value, skipped);
                    if (changed <= 0)
                        continue;
                    files++;
                    keys += changed;
                }
                catch (Exception exception)
                {
                    failed++;
                    skipped.Add($"{pair.Key} — ошибка: {exception.Message}");
                    Debug.LogException(exception);
                }
            }

            var result = $"Исправлено ключей: {keys} в файлах: {files}" + (failed > 0 ? $", ошибок: {failed}" : string.Empty) +
                         (isIds && keys > 0 ? ". Новые id появятся после импорта (при выключенном Auto Refresh — после Refresh)" : string.Empty);
            return skipped.Count == 0 ? result : $"{result}\nПропущено:\n{string.Join("\n", skipped)}";
        }

        // Группа «сценарий + ключ»; пустая метка — каждая находка отдельно
        private static string GroupKey(CheckFinding finding) =>
            finding.CategoryId == NaniSaveScriptCheck.CategoryEmptySave
                ? $"{finding.Location.AssetPath}|{finding.Location.PropertyPath}"
                : $"{finding.Location.AssetPath}|{finding.Target}";

        private static int FixIds(string path, List<CheckFinding> findings, List<string> skipped)
        {
            if (!TryReadLines(path, out var file, skipped))
                return 0;

            var syntax = Compiler.Syntax;
            var count = 0;
            foreach (var group in findings.GroupBy(f => f.Target))
            {
                var token = syntax.TextIdOpen + group.Key + syntax.TextIdClose;
                if (file.Text.Contains(syntax.TextIdOpen + LocalizableText.RefPrefix + group.Key + syntax.TextIdClose))
                {
                    skipped.Add($"{path}: id «{group.Key}» — на него ссылаются (&id), после смены ссылки повиснут");
                    continue;
                }

                foreach (var line in group.Select(f => f.Location.Line).Distinct())
                {
                    if (!file.HasLine(line) || !file.Lines[line - 1].Contains(token))
                    {
                        skipped.Add($"{path} — строка {line} без «{token}»: файл изменён после прогона");
                        return 0;
                    }

                    file.Lines[line - 1] = file.Lines[line - 1].Replace(token, string.Empty);
                }

                count++;
            }

            if (count > 0)
                file.WriteAndImport();
            return count;
        }

        private static int FixLabels(string path, List<CheckFinding> findings, List<string> skipped)
        {
            if (!TryReadLines(path, out var file, skipped))
                return 0;

            var used = ReadLabels(path);
            var count = 0;
            foreach (var byLine in findings.GroupBy(f => f.Location.Line).OrderBy(g => g.Key))
            {
                var line = byLine.Key;
                var expected = byLine.Select(f => f.Target).Distinct().ToList();
                if (!file.HasLine(line) || expected.Count != 1)
                {
                    skipped.Add($"{path} — строка {line}: файл изменён после прогона");
                    return 0;
                }

                var key = NewKey(used);
                if (!TryReplaceSaveLabel(file.Lines[line - 1], expected[0], key, out var replaced, out var reason))
                {
                    skipped.Add($"{path} — строка {line}: {reason}");
                    return 0;
                }

                file.Lines[line - 1] = replaced;
                count++;
            }

            if (count > 0)
                file.WriteAndImport();
            return count;
        }

        // Метки сценария по текущему ассету — новые ключи не должны совпасть ни с одной
        private static HashSet<string> ReadLabels(string path)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            var script = AssetDatabase.LoadAssetAtPath<Script>(path);
            if (script == null)
                return used;
            foreach (var command in script.Playlist)
                if (NaniSaveScriptRules.ReadSaveLabel(command, out var label) == NaniSaveMetaLabelState.Label)
                    used.Add(label);
            return used;
        }

        private static string NewKey(HashSet<string> used)
        {
            string key;
            do key = Guid.NewGuid().ToString("N").Substring(0, 8);
            while (!used.Add(key));
            return key;
        }

        /// <summary>
        /// Заменить на строке значение всех пар <c>SAVE</c> в единственном параметре <c>meta:</c> (вне кавычек, на
        /// границе параметра, без учёта регистра имени) на <c>SAVE=&lt;key&gt;</c>; голый <c>SAVE</c> дополняется.
        /// Только если метка на строке — та, что в находке (<paramref name="expected"/>; пусто — пустая метка), по
        /// общему правилу <see cref="NaniSaveScriptRules.ParseSaveLabel"/>: иначе файл правили после прогона.
        /// </summary>
        internal static bool TryReplaceSaveLabel(string line, string expected, string key, out string result,
            out string reason)
        {
            result = line;
            var assign = Compiler.Syntax.ParameterAssign;
            var marker = NaniSaveScriptRules.MetaParameter + assign;
            var starts = FindParameterStarts(line, marker);
            if (starts.Count != 1)
            {
                reason = starts.Count == 0 ? $"нет параметра {marker}" : $"параметр {marker} встречается {starts.Count} раз";
                return false;
            }

            var valueStart = starts[0] + marker.Length;
            int valueEnd;
            if (valueStart < line.Length && line[valueStart] == '"')
            {
                valueStart++;
                valueEnd = valueStart;
                while (valueEnd < line.Length && !(line[valueEnd] == '"' && line[valueEnd - 1] != '\\'))
                    valueEnd++;
                if (valueEnd >= line.Length)
                {
                    reason = "не закрыта кавычка значения meta";
                    return false;
                }
            }
            else
            {
                valueEnd = valueStart;
                var inlinedClose = Compiler.Syntax.InlinedClose;
                while (valueEnd < line.Length && !char.IsWhiteSpace(line[valueEnd])
                                              && string.CompareOrdinal(line, valueEnd, inlinedClose, 0, inlinedClose.Length) != 0)
                    valueEnd++;
            }

            var value = line.Substring(valueStart, valueEnd - valueStart);
            var state = NaniSaveScriptRules.ParseSaveLabel(value, out var current);
            var matches = string.IsNullOrEmpty(expected)
                ? state == NaniSaveMetaLabelState.Empty
                : state == NaniSaveMetaLabelState.Label && string.Equals(current, expected, StringComparison.Ordinal);
            if (!matches)
            {
                reason = $"метка на строке не «{expected}» — файл изменён после прогона";
                return false;
            }

            var pairs = value.Split(';');
            var found = false;
            for (var p = 0; p < pairs.Length; p++)
            {
                var eq = pairs[p].IndexOf('=');
                var pairKey = (eq < 0 ? pairs[p] : pairs[p].Substring(0, eq)).Trim();
                if (!string.Equals(pairKey, NaniSaveScriptRules.SaveKey, StringComparison.Ordinal))
                    continue;
                pairs[p] = $"{NaniSaveScriptRules.SaveKey}={key}";
                found = true;
            }

            if (!found)
            {
                reason = $"в {marker} нет ключа {NaniSaveScriptRules.SaveKey}";
                return false;
            }

            result = line.Substring(0, valueStart) + string.Join(";", pairs) + line.Substring(valueEnd);
            reason = null;
            return true;
        }

        // Начала «meta:» вне кавычек и на границе параметра (перед ним пробел), имя — без учёта регистра
        private static List<int> FindParameterStarts(string line, string marker)
        {
            var starts = new List<int>();
            var inQuotes = false;
            for (var k = 0; k < line.Length; k++)
            {
                if (line[k] == '"' && (k == 0 || line[k - 1] != '\\'))
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (inQuotes || k == 0 || !char.IsWhiteSpace(line[k - 1]))
                    continue;
                if (string.Compare(line, k, marker, 0, marker.Length, StringComparison.OrdinalIgnoreCase) == 0)
                    starts.Add(k);
            }

            return starts;
        }

        private static bool TryReadLines(string path, out ScriptFile file, List<string> skipped)
        {
            file = ScriptFile.Read(path);
            if (file.Lines.Count == ScriptParser.SplitText(file.Text).Length)
                return true;
            skipped.Add($"{path} — разбивка на строки не совпала с Naninovel, файл не тронут");
            return false;
        }

        /// <summary>Текст сценария построчно с сохранением окончаний строк и BOM</summary>
        private sealed class ScriptFile
        {
            private string _path;
            private bool _bom;
            private readonly List<string> _endings = new();

            public string Text { get; private set; }
            public List<string> Lines { get; } = new();

            public bool HasLine(int line) => line >= 1 && line <= Lines.Count;

            public static ScriptFile Read(string path)
            {
                var bytes = File.ReadAllBytes(path);
                var bom = bytes.Length >= 3 && bytes[0] == Bom[0] && bytes[1] == Bom[1] && bytes[2] == Bom[2];
                var text = new UTF8Encoding(false).GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
                var file = new ScriptFile { _path = path, _bom = bom, Text = text };
                var start = 0;
                for (var k = 0; k < text.Length; k++)
                {
                    if (text[k] != '\r' && text[k] != '\n')
                        continue;
                    var length = text[k] == '\r' && k + 1 < text.Length && text[k + 1] == '\n' ? 2 : 1;
                    file.Lines.Add(text.Substring(start, k - start));
                    file._endings.Add(text.Substring(k, length));
                    k += length - 1;
                    start = k + 1;
                }

                file.Lines.Add(text.Substring(start));
                file._endings.Add(string.Empty);
                return file;
            }

            public void WriteAndImport()
            {
                var builder = new StringBuilder();
                for (var k = 0; k < Lines.Count; k++)
                    builder.Append(Lines[k]).Append(_endings[k]);
                var body = new UTF8Encoding(false).GetBytes(builder.ToString());
                File.WriteAllBytes(_path, _bom ? Bom.Concat(body).ToArray() : body);
                AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport);
            }
        }
    }
}
