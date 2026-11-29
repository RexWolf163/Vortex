using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Naninovel;
using Naninovel.ManagedText;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Документ Managed Text, прочитанный для проверки: разбор Naninovel, номера строк ключей, дубли ключей и
    /// теги шапки «&lt;src&gt; to &lt;dst&gt;».
    /// </summary>
    /// <remarks>
    /// Разбор — <see cref="ManagedTextUtils"/> (тот же, что у Naninovel). Номера строк и дубли — построчный
    /// просмотр: в инлайн-формате ключ — текст до первого «:» в строке, которая не комментарий; в многострочном —
    /// строка «# ключ». Если разбор Naninovel упал, <see cref="Parsed"/> = null, причина в <see cref="ParseError"/>.
    /// </remarks>
    internal sealed class LocalizationDocument
    {
        private static readonly Regex HeaderRegex = new(@"<([^<>\s]+)>.*?\bto\b.*?<([^<>\s]+)>", RegexOptions.Compiled);

        /// <summary>Путь файла (<c>Assets/...</c>).</summary>
        public string AssetPath { get; }

        /// <summary>Результат разбора; null — разбор не удался.</summary>
        public ManagedTextDocument Parsed { get; }

        /// <summary>Причина неудачного разбора; пусто, если разобран.</summary>
        public string ParseError { get; }

        /// <summary>Тег исходной локали из шапки; null — шапки нет.</summary>
        public string HeaderSource { get; }

        /// <summary>Тег целевой локали из шапки; null — шапки нет.</summary>
        public string HeaderTarget { get; }

        /// <summary>Номер строки (с 1) первого вхождения ключа.</summary>
        public IReadOnlyDictionary<string, int> KeyLines { get; }

        /// <summary>Повторные вхождения ключей: ключ и номер строки повтора.</summary>
        public IReadOnlyList<(string key, int line)> Duplicates { get; }

        /// <summary>
        /// Строки с управляющими символами (NUL и прочие C0, кроме табуляции и переводов строк; DEL; BOM внутри
        /// текста): ключ записи (последний ключ до строки, может быть пустым), номер строки, перечень символов.
        /// </summary>
        public IReadOnlyList<(string key, int line, string symbols)> ControlCharacters { get; }

        private LocalizationDocument(string assetPath, ManagedTextDocument parsed, string parseError,
            string headerSource, string headerTarget, Dictionary<string, int> keyLines,
            List<(string, int)> duplicates, List<(string, int, string)> controlCharacters)
        {
            AssetPath = assetPath;
            Parsed = parsed;
            ParseError = parseError ?? string.Empty;
            HeaderSource = headerSource;
            HeaderTarget = headerTarget;
            KeyLines = keyLines;
            Duplicates = duplicates;
            ControlCharacters = controlCharacters;
        }

        /// <summary>Номер строки ключа; 0 — ключа в файле нет.</summary>
        public int LineOf(string key) => KeyLines.TryGetValue(key, out var line) ? line : 0;

        /// <summary>Прочитать и разобрать файл.</summary>
        /// <param name="assetPath">Путь файла.</param>
        /// <param name="multiline">Многострочный формат (сценарии, документы из списка конфигурации).</param>
        public static LocalizationDocument Load(string assetPath, bool multiline)
        {
            var text = File.ReadAllText(assetPath);

            ManagedTextDocument parsed = null;
            string error = null;
            try
            {
                parsed = multiline
                    ? ManagedTextUtils.ParseMultiline(text)
                    : ManagedTextUtils.ParseInline(text, assetPath);
            }
            catch (Exception e)
            {
                error = e.Message;
            }

            string headerSource = null, headerTarget = null;
            var keyLines = new Dictionary<string, int>(StringComparer.Ordinal);
            var duplicates = new List<(string, int)>();
            var controlCharacters = new List<(string, int, string)>();
            string lastKey = string.Empty;
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].TrimEnd('\r').TrimStart();
                var symbols = ControlSymbols(line);
                if (symbols != null)
                {
                    // Инлайн-формат: ключ в той же строке; многострочный — последний «# ключ» выше.
                    var colon = line.IndexOf(':');
                    var ownKey = !multiline && line.Length > 0 && line[0] != ';' && colon > 0
                        ? line.Substring(0, colon).Trim()
                        : lastKey;
                    controlCharacters.Add((ownKey, i + 1, symbols));
                }

                if (line.Length == 0)
                    continue;

                if (line[0] == ';')
                {
                    if (headerSource == null && keyLines.Count == 0)
                    {
                        var header = HeaderRegex.Match(line);
                        if (header.Success)
                        {
                            headerSource = header.Groups[1].Value;
                            headerTarget = header.Groups[2].Value;
                        }
                    }

                    continue;
                }

                string key;
                if (multiline)
                {
                    if (line[0] != '#')
                        continue;
                    key = line.Substring(1).Trim();
                }
                else
                {
                    var colon = line.IndexOf(':');
                    if (colon <= 0)
                        continue;
                    key = line.Substring(0, colon).Trim();
                }

                if (key.Length == 0)
                    continue;
                lastKey = key;
                if (!keyLines.TryAdd(key, i + 1))
                    duplicates.Add((key, i + 1));
            }

            return new LocalizationDocument(assetPath, parsed, error, headerSource, headerTarget, keyLines, duplicates,
                controlCharacters);
        }

        /// <summary>
        /// Управляющие символы строки (без завершающего <c>\r</c>): C0, кроме табуляции; DEL; U+FEFF. null — нет.
        /// </summary>
        private static string ControlSymbols(string line)
        {
            List<string> found = null;
            foreach (var c in line)
            {
                if (c == '\t' || (c >= ' ' && c != '\u007F' && c != '﻿'))
                    continue;
                var name = c switch
                {
                    '\0' => "NUL",
                    '\u007F' => "DEL",
                    '﻿' => "BOM",
                    _ => "управляющий"
                };
                var symbol = $"U+{(int)c:X4} ({name})";
                found ??= new List<string>();
                if (!found.Contains(symbol))
                    found.Add(symbol);
            }

            return found == null ? null : string.Join(", ", found);
        }

        /// <summary>
        /// Исходный текст из комментария записи: строки без префикса аннотации, через перевод строки.
        /// </summary>
        public static string SourcePart(string comment, string annotationPrefix)
        {
            if (string.IsNullOrEmpty(comment))
                return string.Empty;

            var parts = new List<string>();
            foreach (var raw in comment.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (!string.IsNullOrEmpty(annotationPrefix) && line.StartsWith(annotationPrefix, StringComparison.Ordinal))
                    continue;
                parts.Add(line);
            }

            return string.Join("\n", parts).Trim();
        }
    }
}
