using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Vortex.NaniExtensions.LocalizationSystem.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Пункт «совпадение текстовых файлов и Vortex-ассета»: строит данные так же, как команда
    /// «(Nani) Load data» (<c>LocalizationPreset.LoadData</c>), и сравнивает с тем, что сохранено в ассете —
    /// ключи, тексты по языкам и список языков. Расхождение значит: ассет не перезагружен после правки файлов.
    /// </summary>
    /// <remarks>
    /// Сборка повторяет загрузчик вместе с его правилами: строка-комментарий — начинается с «;»; ключ — до первого
    /// «:»; <c>\n</c> и <c>\t</c> в значении — настоящие символы (как в <c>LanguageData</c>); пустое значение
    /// в локали оставляет текст базового файла; папка-язык — имя из файла языков, остальные
    /// папки обходятся вглубь; в папке языка берутся TextAsset с именами базовых файлов. Ассет читается через
    /// <see cref="SerializedObject"/> — поля пресета внутренние.
    /// </remarks>
    internal static class VortexAssetPass
    {
        private sealed class Entry
        {
            public readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal);
        }

        public static void Run(LocalizationFindings sink, string defaultLocale)
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(LocalizationPreset)}"))
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var preset = AssetDatabase.LoadAssetAtPath<LocalizationPreset>(assetPath);
                if (preset != null)
                    CheckPreset(sink, preset, assetPath, defaultLocale);
            }
        }

        private static void CheckPreset(LocalizationFindings sink, LocalizationPreset preset, string assetPath,
            string defaultLocale)
        {
            var so = new SerializedObject(preset);
            var owner = preset.name;

            var files = new List<TextAsset>();
            var filesProperty = so.FindProperty("files");
            for (var i = 0; i < filesProperty.arraySize; i++)
                if (filesProperty.GetArrayElementAtIndex(i).objectReferenceValue is TextAsset file)
                    files.Add(file);

            var languagesAsset = so.FindProperty("languages").objectReferenceValue as TextAsset;
            var folder = so.FindProperty("path").stringValue;
            if (languagesAsset == null || string.IsNullOrEmpty(folder))
            {
                sink.Add(new FindingLocation(assetPath, 0, owner, "languages/path", owner), null, null,
                    LocalizationCategories.Structure, "в ассете не заданы файл языков или путь к папкам локализации");
                return;
            }

            var expected = BuildExpected(files, languagesAsset, folder, defaultLocale, out var expectedLanguages);
            var stored = ReadStored(so, out var storedLanguages);

            if (!expectedLanguages.SetEquals(storedLanguages))
            {
                var missing = expectedLanguages.Except(storedLanguages).OrderBy(l => l);
                var extra = storedLanguages.Except(expectedLanguages).OrderBy(l => l);
                sink.Add(new FindingLocation(assetPath, 0, owner, "langsKeys", owner), null, null,
                    LocalizationCategories.VortexAsset,
                    $"языки: нет в ассете [{string.Join(", ", missing)}], лишние [{string.Join(", ", extra)}]");
            }

            foreach (var (key, entry) in expected)
            {
                var location = new FindingLocation(assetPath, 0, owner, key, owner);
                if (!stored.TryGetValue(key, out var storedEntry))
                {
                    sink.Add(location, null, null, LocalizationCategories.VortexAsset, "ключа нет в ассете");
                    continue;
                }

                var differs = entry.Texts.Keys.Union(storedEntry.Texts.Keys)
                    .Where(lang => !entry.Texts.TryGetValue(lang, out var a) ||
                                   !storedEntry.Texts.TryGetValue(lang, out var b) || a != b)
                    .OrderBy(l => l, StringComparer.Ordinal).ToList();
                if (differs.Count == 0)
                {
                    sink.AddOk(location);
                    continue;
                }

                var first = differs[0];
                entry.Texts.TryGetValue(first, out var fileText);
                storedEntry.Texts.TryGetValue(first, out var assetText);
                sink.Add(location, fileText, null, LocalizationCategories.VortexAsset,
                    $"тексты отличаются ({differs.Count}): {string.Join(", ", differs.Take(8))}" +
                    $"{(differs.Count > 8 ? ", …" : string.Empty)}; {first}: в файлах «{fileText}», " +
                    $"в ассете «{assetText}»");
            }

            foreach (var key in stored.Keys)
                if (!expected.ContainsKey(key))
                    sink.Add(new FindingLocation(assetPath, 0, owner, key, owner), null, null,
                        LocalizationCategories.VortexAsset, "ключ есть в ассете, но не в файлах");
        }

        private static Dictionary<string, Entry> ReadStored(SerializedObject so, out HashSet<string> languages)
        {
            languages = new HashSet<string>(StringComparer.Ordinal);
            var langsKeys = so.FindProperty("langsKeys");
            for (var i = 0; i < langsKeys.arraySize; i++)
                languages.Add(langsKeys.GetArrayElementAtIndex(i).stringValue);

            var result = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var localeData = so.FindProperty("localeData");
            for (var i = 0; i < localeData.arraySize; i++)
            {
                var item = localeData.GetArrayElementAtIndex(i);
                var entry = new Entry();
                var texts = item.FindPropertyRelative("texts");
                for (var t = 0; t < texts.arraySize; t++)
                {
                    var text = texts.GetArrayElementAtIndex(t);
                    entry.Texts[text.FindPropertyRelative("language").stringValue] =
                        text.FindPropertyRelative("text").stringValue;
                }

                result[item.FindPropertyRelative("key").stringValue] = entry;
            }

            return result;
        }

        #region Повтор LocalizationPreset.LoadData

        private static Dictionary<string, Entry> BuildExpected(List<TextAsset> files, TextAsset languagesAsset,
            string folder, string defaultLocale, out HashSet<string> languages)
        {
            var languageKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in languagesAsset.text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var key = line.Split(':')[0].Trim();
                if (!string.IsNullOrWhiteSpace(key))
                    languageKeys.Add(key);
            }

            var index = new Dictionary<string, Entry>(StringComparer.Ordinal);
            foreach (var file in files)
            foreach (var (key, value) in ReadPairs(file.text))
            {
                var entry = new Entry();
                entry.Texts[defaultLocale] = value;
                index[key] = entry;
            }

            languages = new HashSet<string>(StringComparer.Ordinal) { defaultLocale };
            ParseFolder(folder, files, languageKeys, index, languages);
            return index;
        }

        private static void ParseFolder(string path, List<TextAsset> files, HashSet<string> languageKeys,
            Dictionary<string, Entry> index, HashSet<string> languages)
        {
            var combined = Path.Combine(Application.dataPath, path);
            if (!Directory.Exists(combined))
                return;

            foreach (var dir in Directory.GetDirectories(combined))
            {
                var name = dir.Substring(combined.Length + 1);
                var subPath = Path.Combine(path, name);
                if (!languageKeys.Contains(name))
                    ParseFolder(subPath, files, languageKeys, index, languages);
                else
                    ParseLanguage(subPath, files, index, languages);
            }
        }

        private static void ParseLanguage(string path, List<TextAsset> files, Dictionary<string, Entry> index,
            HashSet<string> languages)
        {
            var language = Path.GetFileName(path);
            languages.Add(language);

            var fileNames = new HashSet<string>(files.Select(f => f.name), StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:TextAsset", new[] { Path.Combine("Assets", path) }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null || !fileNames.Contains(asset.name))
                    continue;

                var baseFile = files.First(f => f.name == asset.name);
                foreach (var (key, value) in ReadPairs(baseFile.text))
                    if (index.TryGetValue(key, out var entry))
                        entry.Texts[language] = value;

                // Пустоту загрузчик проверяет до замены escape; «\n» непустое и до, и после — порядок не важен.
                foreach (var (key, value) in ReadPairs(asset.text))
                    if (index.TryGetValue(key, out var entry) && !string.IsNullOrWhiteSpace(value))
                        entry.Texts[language] = value;
            }
        }

        /// <summary>
        /// Пары «ключ: значение» как их читает загрузчик. Значение — в том виде, в каком его сохранит
        /// <c>LanguageData</c>: <c>\n</c> и <c>\t</c> заменены настоящими символами.
        /// </summary>
        private static IEnumerable<(string key, string value)> ReadPairs(string text)
        {
            foreach (var line in text.Split('\n'))
            {
                if (line.TrimStart().StartsWith(";"))
                    continue;
                var parts = line.Split(':');
                if (parts.Length < 2)
                    continue;
                var key = parts[0].Trim();
                if (string.IsNullOrWhiteSpace(key))
                    continue;
                var value = string.Join(":", parts.Skip(1)).Trim();
                yield return (key, value.Replace("\\n", "\n").Replace("\\t", "\t"));
            }
        }

        #endregion
    }
}
