using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;

namespace Vortex.Unity.DataTestsSystem.Checks.Localization
{
    /// <summary>
    /// Ассеты <c>LocalizationPreset</c> любого драйвера локализации: файлового (Naninovel) и облачного (Google Sheets).
    /// Тип не подключается — пресеты ищутся по имени класса и читаются через <see cref="SerializedObject"/>: у обоих
    /// драйверов данные лежат одинаково — <c>localeData[].key</c> и <c>localeData[].texts[].language / text</c>.
    /// </summary>
    internal static class LocalizationPresetAssets
    {
        private const string TypeName = "LocalizationPreset";
        private const string LocaleData = "localeData";

        /// <summary>Пресет: путь ассета и его сериализованное представление.</summary>
        public readonly struct Preset
        {
            public readonly string Path;
            public readonly SerializedObject Data;

            public Preset(string path, SerializedObject data)
            {
                Path = path;
                Data = data;
            }
        }

        /// <summary>
        /// Пресеты проекта вне исключённых папок. Ассет с тем же именем класса, но без <c>localeData</c>, —
        /// не пресет локализации, пропускается.
        /// </summary>
        public static List<Preset> Collect(DataTestsSettings settings)
        {
            var result = new List<Preset>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{TypeName}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (settings != null && ProjectFiles.IsExcluded(path, settings))
                    continue;
                var asset = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                if (asset == null || asset.GetType().Name != TypeName)
                    continue;
                var data = new SerializedObject(asset);
                if (data.FindProperty(LocaleData) != null)
                    result.Add(new Preset(path, data));
            }

            return result;
        }

        /// <summary>Ключи пресета.</summary>
        public static IEnumerable<string> Keys(Preset preset)
        {
            var localeData = preset.Data.FindProperty(LocaleData);
            for (var i = 0; i < localeData.arraySize; i++)
                yield return localeData.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue;
        }

        /// <summary>Тексты пресета: ключ, язык и текст каждой записи.</summary>
        public static IEnumerable<(string key, string language, string text)> Texts(Preset preset)
        {
            var localeData = preset.Data.FindProperty(LocaleData);
            for (var i = 0; i < localeData.arraySize; i++)
            {
                var entry = localeData.GetArrayElementAtIndex(i);
                var key = entry.FindPropertyRelative("key").stringValue;
                var texts = entry.FindPropertyRelative("texts");
                for (var j = 0; j < texts.arraySize; j++)
                {
                    var text = texts.GetArrayElementAtIndex(j);
                    yield return (key, text.FindPropertyRelative("language").stringValue,
                        text.FindPropertyRelative("text").stringValue);
                }
            }
        }
    }
}
