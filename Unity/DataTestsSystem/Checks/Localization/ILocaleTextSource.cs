using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.Config;

namespace Vortex.Unity.DataTestsSystem.Checks.Localization
{
    /// <summary>
    /// Дополнительный источник текстов локалей для проверки Locale Fonts — тексты, которых нет в
    /// <c>LocalizationPreset</c> (например, реплики сценариев Naninovel). Реализации находятся через <c>TypeCache</c>;
    /// нужен публичный конструктор без параметров.
    /// </summary>
    public interface ILocaleTextSource
    {
        /// <summary>Добавить тексты локалей в <paramref name="sink"/>; исключённые папки пропускаются.</summary>
        void Collect(DataTestsSettings settings, LocaleTextSink sink);
    }

    /// <summary>
    /// Приёмник текстов локалей: для каждой локали — символы, которые рисуются глифом, и первое место, где каждый
    /// встретился.
    /// </summary>
    public sealed class LocaleTextSink
    {
        internal readonly Dictionary<string, Dictionary<int, (string path, string key)>> Locales = new();

        /// <summary>Добавить текст локали.</summary>
        /// <param name="locale">Локаль (тег или имя языка — как в источнике).</param>
        /// <param name="text">Текст.</param>
        /// <param name="path">Файл, где текст встретился (для отчёта).</param>
        /// <param name="key">Ключ записи (для отчёта).</param>
        public void Add(string locale, string text, string path, string key)
        {
            if (string.IsNullOrEmpty(locale) || string.IsNullOrEmpty(text))
                return;
            if (!Locales.TryGetValue(locale, out var characters))
                Locales[locale] = characters = new Dictionary<int, (string, string)>();

            for (var i = 0; i < text.Length; i++)
            {
                int codepoint;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    codepoint = char.ConvertToUtf32(text[i], text[i + 1]);
                    i++;
                }
                else
                    codepoint = text[i];

                if (IsRendered(codepoint) && !characters.ContainsKey(codepoint))
                    characters[codepoint] = (path, key);
            }
        }

        /// <summary>Символ рисуется глифом: не пробельный, не управляющий, не форматный.</summary>
        private static bool IsRendered(int codepoint)
        {
            var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(codepoint);
            return category != System.Globalization.UnicodeCategory.SpaceSeparator &&
                   category != System.Globalization.UnicodeCategory.LineSeparator &&
                   category != System.Globalization.UnicodeCategory.ParagraphSeparator &&
                   category != System.Globalization.UnicodeCategory.Control &&
                   category != System.Globalization.UnicodeCategory.Format &&
                   category != System.Globalization.UnicodeCategory.Surrogate &&
                   category != System.Globalization.UnicodeCategory.OtherNotAssigned;
        }
    }
}
