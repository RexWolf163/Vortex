using System;
using System.Collections.Generic;
using System.IO;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Настройки проверки локализации: где полное совпадение перевода с исходником допустимо. Хранятся в
    /// <c>ProjectSettings/DataTestsLocalization.asset</c> (общие для команды); редактируются на странице
    /// <c>Project Settings → Vortex/Data Tests/Localization</c>.
    /// </summary>
    /// <remarks>
    /// Списки пустые по умолчанию: допустимость задаёт разработчик. Для исключённого языка или ключа совпадение
    /// с исходником не считается ни «Совпадает с исходником», ни «Кириллицей».
    /// </remarks>
    [UnityEditor.FilePath("ProjectSettings/DataTestsLocalization.asset",
        UnityEditor.FilePathAttribute.Location.ProjectFolder)]
    internal sealed class LocalizationCheckSettings : ScriptableSingleton<LocalizationCheckSettings>
    {
        [SerializeField, LabelText("Языки (теги)")]
        [Tooltip("Теги языков (например, uk), где совпадение перевода с исходником допустимо для всех ключей.")]
        [ListDrawerSettings(DefaultExpandedState = true, ShowFoldout = false)]
        [ValueDropdown(nameof(LanguageOptions), IsUniqueList = true, DrawDropdownForListElements = false,
            DropdownTitle = "Языки")]
        private string[] identicalAllowedLanguages = new string[0];

        [SerializeField, LabelText("Ключи")]
        [Tooltip("Ключи записей, у которых совпадение перевода с исходником допустимо во всех языках.")]
        [ListDrawerSettings(DefaultExpandedState = true, ShowFoldout = false)]
        [ValueDropdown(nameof(KeyOptions), IsUniqueList = true, DrawDropdownForListElements = false,
            DropdownTitle = "Ключи")]
        private string[] identicalAllowedKeys = new string[0];

        /// <summary>Варианты языков для выпадашки; null — не собраны (соберутся при первом обращении).</summary>
        private static List<ValueDropdownItem<string>> _languageOptions;

        /// <summary>Варианты ключей для выпадашки; null — не собраны (соберутся при первом обращении).</summary>
        private static List<ValueDropdownItem<string>> _keyOptions;

        /// <summary>Снимок списков для прогона: множества тегов и ключей.</summary>
        public IdenticalExclusions Snapshot() => new(identicalAllowedLanguages, identicalAllowedKeys);

        /// <summary>Сохранить на диск (после правки на странице настроек).</summary>
        public void SaveToDisk() => Save(true);

        /// <summary>
        /// Сбросить варианты выпадашек: пересоберутся при следующем обращении (открытие страницы настроек).
        /// </summary>
        public static void ResetOptions()
        {
            _languageOptions = null;
            _keyOptions = null;
        }

        /// <summary>
        /// Теги языков конфигурации локализации Naninovel, кроме исходной локали (для неё исключение не имеет смысла).
        /// </summary>
        private static IEnumerable<ValueDropdownItem<string>> LanguageOptions()
        {
            if (_languageOptions != null)
                return _languageOptions;

            var l10n = Configuration.GetOrDefault<LocalizationConfiguration>();
            var tags = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var language in l10n.Languages)
                if (language.Tag != l10n.SourceLocale)
                    tags.Add(language.Tag);

            _languageOptions = new List<ValueDropdownItem<string>>();
            foreach (var tag in tags)
                _languageOptions.Add(new ValueDropdownItem<string>(tag, tag));
            return _languageOptions;
        }

        /// <summary>
        /// Ключи записей исходных документов Managed Text, сгруппированные по документу («документ/ключ»). Ключи строк
        /// сценариев (хэши) не предлагаются — их можно вписать вручную.
        /// </summary>
        private static IEnumerable<ValueDropdownItem<string>> KeyOptions()
        {
            if (_keyOptions != null)
                return _keyOptions;

            var paths = NaniLocalizationPaths.Resolve();
            var items = new List<(string documentPath, string key)>();
            foreach (var file in Directory.EnumerateFiles(paths.TextRoot, "*.txt", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                var relative = assetPath.Substring(paths.TextRoot.Length + 1);
                var documentPath = relative.Substring(0, relative.Length - ".txt".Length);
                var document = LocalizationDocument.Load(assetPath, paths.ManagedText.IsMultilineDocument(documentPath));
                if (document.Parsed == null)
                    continue;
                foreach (var record in document.Parsed.Records)
                    items.Add((documentPath, record.Key));
            }

            items.Sort((a, b) =>
            {
                var byDocument = string.Compare(a.documentPath, b.documentPath, StringComparison.Ordinal);
                return byDocument != 0 ? byDocument : string.Compare(a.key, b.key, StringComparison.Ordinal);
            });

            _keyOptions = new List<ValueDropdownItem<string>>();
            foreach (var (documentPath, key) in items)
                _keyOptions.Add(new ValueDropdownItem<string>($"{documentPath}/{key}", key));
            return _keyOptions;
        }
    }

    /// <summary>Исключения из проверки «полное совпадение с исходником» на время одного прогона.</summary>
    internal sealed class IdenticalExclusions
    {
        private readonly HashSet<string> _languages;
        private readonly HashSet<string> _keys;

        public IdenticalExclusions(IEnumerable<string> languages, IEnumerable<string> keys)
        {
            _languages = Clean(languages, StringComparer.OrdinalIgnoreCase);
            _keys = Clean(keys, StringComparer.Ordinal);
        }

        /// <summary>Совпадение с исходником допустимо для этой локали и ключа.</summary>
        public bool IsAllowed(string locale, string key) => _languages.Contains(locale) || _keys.Contains(key);

        private static HashSet<string> Clean(IEnumerable<string> values, StringComparer comparer)
        {
            var result = new HashSet<string>(comparer);
            foreach (var value in values)
                if (!string.IsNullOrWhiteSpace(value))
                    result.Add(value.Trim());
            return result;
        }
    }
}
