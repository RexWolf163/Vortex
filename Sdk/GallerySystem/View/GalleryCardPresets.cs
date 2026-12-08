#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Пресеты карточек галереи в проекте (только редактор): ассеты-пресеты записей базы, чья запись реализует
    /// <see cref="IGalleryCard"/>. Источник выпадающих списков имён карточек в инспекторе галереи и проверки DataTests
    /// «Gallery».
    /// </summary>
    public static class GalleryCardPresets
    {
        /// <summary>Пресет карточки галереи в проекте: путь ассета, тип пресета, имя записи.</summary>
        public readonly struct Entry
        {
            public readonly string Path;
            public readonly Type PresetType;
            public readonly string Name;

            public Entry(string path, Type presetType, string name)
            {
                Path = path;
                PresetType = presetType;
                Name = name;
            }
        }

        /// <summary>
        /// Все пресеты карточек галереи по пути ассета (по алфавиту путей). <paramref name="isExcluded"/> — путь
        /// пропустить; null — брать все.
        /// </summary>
        public static List<Entry> FindAll(Func<string, bool> isExcluded = null)
        {
            var result = new List<Entry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in FindPresetTypes())
            {
                foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!seen.Add(path) || (isExcluded != null && isExcluded(path)))
                        continue;

                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (asset is IRecordPreset preset && type.IsInstanceOfType(asset))
                            result.Add(new Entry(path, type, preset.Name));
                }
            }

            result.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            return result;
        }

        /// <summary>Имена записей карточек без пустых и повторов, по алфавиту.</summary>
        public static string[] GetNames()
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var entry in FindAll())
                if (!string.IsNullOrWhiteSpace(entry.Name))
                    names.Add(entry.Name);

            var array = new string[names.Count];
            names.CopyTo(array);
            return array;
        }

        /// <summary>
        /// Конкретные типы пресетов (<see cref="ScriptableObject"/>, <see cref="IRecordPreset"/>), у которых запись
        /// <c>RecordPreset&lt;T&gt;</c> реализует <see cref="IGalleryCard"/>.
        /// </summary>
        private static IEnumerable<Type> FindPresetTypes()
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<IRecordPreset>())
            {
                if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters ||
                    !typeof(ScriptableObject).IsAssignableFrom(type))
                    continue;

                var record = FindRecordType(type);
                if (record != null && typeof(IGalleryCard).IsAssignableFrom(record))
                    yield return type;
            }
        }

        /// <summary>Тип записи пресета — аргумент <c>RecordPreset&lt;T&gt;</c> в цепочке базовых типов; нет — null.</summary>
        private static Type FindRecordType(Type presetType)
        {
            for (var current = presetType; current != null; current = current.BaseType)
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(RecordPreset<>))
                    return current.GetGenericArguments()[0];
            return null;
        }
    }
}
#endif
