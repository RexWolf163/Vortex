using System;
using System.Collections.Generic;
using System.IO;
using Naninovel;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Пути и параметры локализации из конфигурации Naninovel: исходные документы Managed Text, корень
    /// локализаций, исходная локаль, разделитель записей и префикс аннотаций.
    /// </summary>
    /// <remarks>
    /// Корни ищутся как папки <c>Resources/Naninovel/&lt;PathPrefix&gt;</c> под <c>Assets</c> — там их читает
    /// провайдер проекта Naninovel. Ровно один корень каждого вида; иначе конфигурация неоднозначна и проверка
    /// падает с перечнем найденного.
    /// </remarks>
    internal sealed class NaniLocalizationPaths
    {
        /// <summary>Папка исходных документов Managed Text (<c>Assets/.../Resources/Naninovel/Text</c>).</summary>
        public string TextRoot { get; }

        /// <summary>Корень локализаций (<c>Assets/.../Resources/Naninovel/Localization</c>).</summary>
        public string L10nRoot { get; }

        /// <summary>Префикс ресурсов Managed Text (<c>Text</c>): подпапка документов внутри папки локали.</summary>
        public string TextPrefix { get; }

        /// <summary>Исходная локаль (её текст — в сценариях и исходных документах).</summary>
        public string SourceLocale { get; }

        /// <summary>Локаль по умолчанию — ею Vortex-ассет помечает исходный текст.</summary>
        public string DefaultLocale { get; }

        /// <summary>Префикс строк-аннотаций в комментариях документов.</summary>
        public string AnnotationPrefix { get; }

        /// <summary>Разделитель записей с несколькими id.</summary>
        public char Separator { get; }

        /// <summary>Теги языков из конфигурации локализации.</summary>
        public IReadOnlyCollection<string> ConfigLanguages { get; }

        /// <summary>Конфигурация Managed Text: какие документы многострочные.</summary>
        public ManagedTextConfiguration ManagedText { get; }

        private NaniLocalizationPaths(string textRoot, string l10nRoot, string textPrefix,
            LocalizationConfiguration l10n, ManagedTextConfiguration managedText)
        {
            TextRoot = textRoot;
            L10nRoot = l10nRoot;
            TextPrefix = textPrefix;
            SourceLocale = l10n.SourceLocale;
            DefaultLocale = string.IsNullOrEmpty(l10n.DefaultLocale) ? l10n.SourceLocale : l10n.DefaultLocale;
            AnnotationPrefix = l10n.AnnotationPrefix;
            Separator = string.IsNullOrEmpty(l10n.RecordSeparator) ? '|' : l10n.RecordSeparator[0];
            ManagedText = managedText;

            var languages = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in l10n.Languages)
                languages.Add(language.Tag);
            ConfigLanguages = languages;
        }

        /// <summary>Путь документа Managed Text в локали.</summary>
        public string LocaleTextPath(string locale, string documentPath) =>
            $"{L10nRoot}/{locale}/{TextPrefix}/{documentPath}.txt";

        /// <summary>Путь документа локализации сценария в локали.</summary>
        public string LocaleScriptPath(string locale, string scriptPath) =>
            $"{L10nRoot}/{locale}/{TextPrefix}/{ManagedTextPaths.ScriptLocalizationPrefix}/{scriptPath}.txt";

        /// <summary>Папка документов сценариев в локали.</summary>
        public string LocaleScriptsRoot(string locale) =>
            $"{L10nRoot}/{locale}/{TextPrefix}/{ManagedTextPaths.ScriptLocalizationPrefix}";

        /// <summary>Прочитать конфигурацию Naninovel и найти корни.</summary>
        /// <exception cref="InvalidOperationException">Корень не найден или их несколько.</exception>
        public static NaniLocalizationPaths Resolve()
        {
            var l10n = Configuration.GetOrDefault<LocalizationConfiguration>();
            var managedText = Configuration.GetOrDefault<ManagedTextConfiguration>();
            var textPrefix = managedText.Loader.PathPrefix;

            var naniRoots = new List<string>();
            foreach (var dir in Directory.EnumerateDirectories("Assets", "Naninovel", SearchOption.AllDirectories))
            {
                var path = dir.Replace('\\', '/');
                if (Path.GetFileName(Path.GetDirectoryName(path)) == "Resources")
                    naniRoots.Add(path);
            }

            var textRoot = SingleRoot(naniRoots, textPrefix, "исходных документов Managed Text");
            var l10nRoot = SingleRoot(naniRoots, l10n.Loader.PathPrefix, "локализаций");
            return new NaniLocalizationPaths(textRoot, l10nRoot, textPrefix, l10n, managedText);
        }

        private static string SingleRoot(List<string> naniRoots, string prefix, string what)
        {
            var found = new List<string>();
            foreach (var root in naniRoots)
            {
                var candidate = $"{root}/{prefix}";
                if (Directory.Exists(candidate))
                    found.Add(candidate);
            }

            if (found.Count == 1)
                return found[0];

            throw new InvalidOperationException(found.Count == 0
                ? $"[DataTests] Не найдена папка {what}: Resources/Naninovel/{prefix}."
                : $"[DataTests] Папок {what} несколько: {string.Join(", ", found)}.");
        }
    }
}
