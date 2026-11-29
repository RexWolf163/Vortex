using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Правила сравнения перевода с исходным текстом записи: разметка и подстановки, кодировка, кириллица,
    /// непереведённый текст; и проверка самого исходника на битые escape. Каждое правило возвращает категорию
    /// и пояснение или ничего.
    /// </summary>
    /// <remarks>
    /// Разметка — то, что ломает показ, а не расхождение оформления с исходником:
    /// <list type="bullet">
    /// <item>теги: набор имён перевода совпадает с исходником; тег, парный в исходнике (открывающих столько же,
    /// сколько закрывающих), парный и в переводе — так ловится <c>&lt;b&gt;</c> вместо <c>&lt;/b&gt;</c>.
    /// Другое число пар (переводчик объединил выделения) — не ошибка;</item>
    /// <item>выражения <c>{…}</c> — дословно, как мультимножество;</item>
    /// <item>число <c>\n</c> и <c>\t</c> совпадает; <c>\буква</c> в переводе, которой нет в исходнике, — битый
    /// перенос. Странный escape исходника (<c>50\50</c>) в переводе может отсутствовать;</item>
    /// <item>число пар скобок: <c>[…]</c>, полноширинные <c>［…］</c> и <c>【…】</c> равнозначны;</item>
    /// <item>markdown — парные <c>**текст**</c> / <c>__текст__</c>, которых нет в исходнике (цензура
    /// <c>f***</c> не считается).</item>
    /// </list>
    /// Кодировка — символ U+FFFD; «?» между буквами латиницы, кириллицы или греческого (в языках без пробелов
    /// между словами «?» вплотную к буквам — норма).
    /// Полное совпадение перевода с исходником — «Совпадает с исходником», если в исходнике есть буквы его
    /// алфавита; для языков на том же алфавите (uk, bg) — только если в тексте есть буквы, которых в языке нет.
    /// Совпадение, разрешённое <see cref="IdenticalExclusions"/>, не даёт ни этой категории, ни «Кириллицы».
    /// </remarks>
    internal static class TranslationRules
    {
        private const string LatinCyrillicGreek = @"A-Za-zÀ-ɏͰ-ϿЀ-ӿ";

        private static readonly Regex TagRegex = new(@"<\s*(/?)\s*([A-Za-z][A-Za-z0-9_\-]*)", RegexOptions.Compiled);
        private static readonly Regex ExpressionRegex = new(@"\{[^{}\r\n]*\}", RegexOptions.Compiled);
        private static readonly Regex BracketRegex = new(@"[\[［【][^\[\]［］【】\r\n]*[\]］】]", RegexOptions.Compiled);
        private static readonly Regex LineEscapeRegex = new(@"\\[nt]", RegexOptions.Compiled);
        private static readonly Regex LetterEscapeRegex = new(@"\\\p{L}", RegexOptions.Compiled);
        private static readonly Regex MarkdownRegex = new(@"\*\*[^*\s][^*]*?\*\*|__[^_\s][^_]*?__", RegexOptions.Compiled);
        private static readonly Regex BrokenQuestionRegex =
            new($@"(?<=[{LatinCyrillicGreek}])\?(?=[{LatinCyrillicGreek}])", RegexOptions.Compiled);
        private static readonly Regex CyrillicRegex = new(@"[Ѐ-ӿ]", RegexOptions.Compiled);
        private static readonly Regex LetterRegex = new(@"\p{L}", RegexOptions.Compiled);

        /// <summary>Языки на кириллице: в их переводах кириллица допустима.</summary>
        private static readonly HashSet<string> CyrillicLanguages = new(StringComparer.OrdinalIgnoreCase)
        {
            "ru", "uk", "be", "bg", "sr", "mk", "kk", "ky", "tg", "mn", "tt", "ba", "cv", "sah", "os", "ce"
        };

        /// <summary>Буквы русского алфавита, которых нет в языке: их появление — текст на русском.</summary>
        private static readonly Dictionary<string, string> ForeignCyrillic = new(StringComparer.OrdinalIgnoreCase)
        {
            { "uk", "ыЫэЭёЁъЪ" },
            { "bg", "ыЫэЭёЁ" },
        };

        /// <summary>Нарушения перевода относительно исходника.</summary>
        /// <param name="sourceLocale">Тег исходной локали.</param>
        /// <param name="locale">Тег локали перевода.</param>
        /// <param name="source">Текущий исходный текст записи.</param>
        /// <param name="translation">Перевод (не пустой).</param>
        /// <param name="identicalAllowed">Совпадение перевода с исходником допустимо (исключение настроек).</param>
        public static List<(string category, string details)> Check(string sourceLocale, string locale, string source,
            string translation, bool identicalAllowed)
        {
            var result = new List<(string, string)>();

            var markup = new List<string>();
            CheckTags(source, translation, markup);
            CompareCounts(ExpressionRegex, source, translation, "выражения {…}", markup, m => m.Value);
            CompareCounts(LineEscapeRegex, source, translation, "переносы", markup, m => m.Value);
            CompareCounts(BracketRegex, source, translation, "скобки", markup, _ => "[…]");
            var foreignEscapes = LetterEscapeRegex.Matches(translation).Select(m => m.Value)
                .Where(e => e != "\\n" && e != "\\t" && source.IndexOf(e, StringComparison.Ordinal) < 0)
                .Distinct().ToList();
            if (foreignEscapes.Count > 0)
                markup.Add($"битый escape {string.Join(" ", foreignEscapes)} (нет в исходнике)");
            if (MarkdownRegex.IsMatch(translation) && !MarkdownRegex.IsMatch(source))
                markup.Add("markdown **…** / __…__ (в исходнике нет)");
            if (markup.Count > 0)
                result.Add((LocalizationCategories.Markup, string.Join("; ", markup)));

            var encoding = new List<string>();
            if (translation.IndexOf('�') >= 0)
                encoding.Add("символ замены U+FFFD");
            if (BrokenQuestionRegex.Matches(translation).Count > BrokenQuestionRegex.Matches(source).Count)
                encoding.Add("«?» внутри слова");
            if (encoding.Count > 0)
                result.Add((LocalizationCategories.Encoding, string.Join("; ", encoding)));

            var identical = string.Equals(source.Trim(), translation.Trim(), StringComparison.Ordinal);
            if (identical && identicalAllowed)
                return result;

            var language = BaseLanguage(locale);
            var cyrillicLanguage = CyrillicLanguages.Contains(language);
            var foreign = ForeignLetters(language, translation);

            if (identical && HasSourceAlphabet(sourceLocale, source) &&
                (!cyrillicLanguage || foreign.Length > 0 || !ForeignCyrillic.ContainsKey(language)))
            {
                result.Add((LocalizationCategories.Untranslated, "перевод дословно равен исходнику"));
                return result;
            }

            if (!cyrillicLanguage && CyrillicRegex.IsMatch(translation))
                result.Add((LocalizationCategories.Cyrillic, "кириллица в переводе на язык без кириллицы"));
            else if (foreign.Length > 0)
                result.Add((LocalizationCategories.Cyrillic, $"буквы {foreign} — их нет в языке {locale}"));

            return result;
        }

        /// <summary>
        /// Битые escape в исходном тексте: <c>\буква</c>, кроме <c>\n</c> и <c>\t</c> (например, <c>миль/час</c>).
        /// null — нарушений нет.
        /// </summary>
        public static string CheckSource(string source)
        {
            var escapes = LetterEscapeRegex.Matches(source).Select(m => m.Value)
                .Where(e => e != "\\n" && e != "\\t").Distinct().ToList();
            return escapes.Count == 0
                ? null
                : $"в исходнике битый escape {string.Join(" ", escapes)} (вероятно, «/» или перенос \\n)";
        }

        private static void CheckTags(string source, string translation, List<string> issues)
        {
            var sourceTags = CountTags(source);
            var translationTags = CountTags(translation);
            if (sourceTags.Count == 0 && translationTags.Count == 0)
                return;

            var missing = sourceTags.Keys.Where(n => !translationTags.ContainsKey(n)).OrderBy(n => n).ToList();
            var extra = translationTags.Keys.Where(n => !sourceTags.ContainsKey(n)).OrderBy(n => n).ToList();
            if (missing.Count > 0)
                issues.Add($"нет тегов исходника: {string.Join(", ", missing)}");
            if (extra.Count > 0)
                issues.Add($"лишние теги: {string.Join(", ", extra)}");

            foreach (var (name, (open, close)) in translationTags.OrderBy(t => t.Key))
            {
                if (!sourceTags.TryGetValue(name, out var s) || s.open != s.close || s.close == 0)
                    continue;
                if (open != close)
                    issues.Add($"тег {name} без пары: открывающих {open}, закрывающих {close}");
            }
        }

        private static Dictionary<string, (int open, int close)> CountTags(string text)
        {
            var result = new Dictionary<string, (int open, int close)>(StringComparer.Ordinal);
            foreach (Match match in TagRegex.Matches(text))
            {
                var name = match.Groups[2].Value.ToLowerInvariant();
                result.TryGetValue(name, out var counts);
                result[name] = match.Groups[1].Value == "/"
                    ? (counts.open, counts.close + 1)
                    : (counts.open + 1, counts.close);
            }

            return result;
        }

        private static string ForeignLetters(string language, string text)
        {
            if (!ForeignCyrillic.TryGetValue(language, out var letters))
                return string.Empty;
            return new string(text.Where(c => letters.IndexOf(c) >= 0).Select(char.ToLowerInvariant).Distinct()
                .OrderBy(c => c).ToArray());
        }

        private static bool HasSourceAlphabet(string sourceLocale, string source) =>
            CyrillicLanguages.Contains(BaseLanguage(sourceLocale))
                ? CyrillicRegex.IsMatch(source)
                : LetterRegex.IsMatch(source);

        private static string BaseLanguage(string locale)
        {
            var dash = locale.IndexOf('-');
            return dash > 0 ? locale.Substring(0, dash) : locale;
        }

        private static void CompareCounts(Regex regex, string source, string translation, string title,
            List<string> issues, Func<Match, string> token)
        {
            var expected = Count(regex, source, token);
            var actual = Count(regex, translation, token);
            if (expected.Count == 0 && actual.Count == 0)
                return;

            var diff = expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal)
                .Select(k => (k, e: expected.TryGetValue(k, out var e) ? e : 0, a: actual.TryGetValue(k, out var a) ? a : 0))
                .Where(x => x.e != x.a)
                .Select(x => $"{x.k}: {x.e}→{x.a}")
                .ToList();
            if (diff.Count > 0)
                issues.Add($"{title} {string.Join(", ", diff)}");
        }

        private static Dictionary<string, int> Count(Regex regex, string text, Func<Match, string> token)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Match match in regex.Matches(text))
            {
                var key = token(match);
                counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
            }

            return counts;
        }
    }
}
