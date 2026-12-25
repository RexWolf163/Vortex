using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Vortex.BattleSystem.Examples.BattleUi.DataTests
{
    /// <summary>
    /// Переводы проекта на всех языках — из ассетов <c>LocalizationPreset</c>, как их видит игра: правки текстовых файлов
    /// видны после загрузки данных в ассет
    /// </summary>
    internal sealed class BattleTexts
    {
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new(StringComparer.OrdinalIgnoreCase);

        private readonly SortedSet<string> _languages = new(StringComparer.Ordinal);

        internal BattleTexts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:LocalizationPreset"))
                Read(new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                    .FindProperty("localeData"));
        }

        /// <summary>Переводы ключа: язык → текст; ключа нет — пусто</summary>
        /// <param name="key">Ключ</param>
        internal IReadOnlyDictionary<string, string> Get(string key) =>
            _texts.TryGetValue(key, out var texts) ? texts : new Dictionary<string, string>();

        /// <summary>Языки, на которых у ключа нет текста</summary>
        /// <param name="key">Ключ</param>
        internal List<string> GetMissing(string key)
        {
            var texts = Get(key);
            return _languages.Where(language => !texts.TryGetValue(language, out var text) || text.Length == 0)
                .ToList();
        }

        private void Read(SerializedProperty entries)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                var key = entry.FindPropertyRelative("key").stringValue;
                if (!_texts.TryGetValue(key, out var byLanguage))
                    _texts[key] = byLanguage = new Dictionary<string, string>(StringComparer.Ordinal);
                var texts = entry.FindPropertyRelative("texts");
                for (var j = 0; j < texts.arraySize; j++)
                {
                    var text = texts.GetArrayElementAtIndex(j);
                    var language = text.FindPropertyRelative("language").stringValue;
                    _languages.Add(language);
                    byLanguage[language] = text.FindPropertyRelative("text").stringValue;
                }
            }
        }
    }
}
