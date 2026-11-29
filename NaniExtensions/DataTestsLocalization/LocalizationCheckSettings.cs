using System;
using System.Collections.Generic;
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
        private string[] identicalAllowedLanguages = new string[0];

        [SerializeField, LabelText("Ключи")]
        [Tooltip("Ключи записей, у которых совпадение перевода с исходником допустимо во всех языках.")]
        [ListDrawerSettings(DefaultExpandedState = true, ShowFoldout = false)]
        private string[] identicalAllowedKeys = new string[0];

        /// <summary>Снимок списков для прогона: множества тегов и ключей.</summary>
        public IdenticalExclusions Snapshot() => new(identicalAllowedLanguages, identicalAllowedKeys);

        /// <summary>Сохранить на диск (после правки на странице настроек).</summary>
        public void SaveToDisk() => Save(true);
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
