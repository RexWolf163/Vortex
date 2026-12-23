#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Vortex.Sdk.OnlineShopSystem.Model;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>
    /// Ассеты товаров в редакторе: поиск и выбор товара в инспекторе.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Товар — ассет в папке <c>Resources</c> и вне папок <c>Editor</c>: его найдёт каталог и он попадёт в сборку.
    /// Ассет в папке <c>Editor</c> — вариант издания, пара ему — товар с тем же именем файла.</item>
    /// <item>Список ассетов хранится 1 с: искать их на каждое событие инспектора дорого.</item>
    /// </list>
    /// </remarks>
    internal static class OnlineGoodsFinder
    {
        private const double CacheLifetime = 1.0;

        private static readonly string AssetFilter = $"t:{nameof(PermanentsGoods)} t:{nameof(ConsumeGoods)}";

        private static List<Entry> _entries;
        private static double _entriesTime;

        /// <summary>Ассет товара: где лежит и чем опознаётся</summary>
        internal readonly struct Entry
        {
            internal Entry(string path, string name, string guid, Type kind)
            {
                Path = path;
                Name = name;
                Guid = guid;
                Kind = kind;
            }

            internal string Path { get; }
            internal string Name { get; }
            internal string Guid { get; }
            internal Type Kind { get; }
        }

        /// <summary>
        /// Товары для <c>[ValueSelector]</c>: подпись → guid. Подпись — «название (файл)»; у совпавших вместо имени файла —
        /// путь. Товары без guid не входят
        /// </summary>
        internal static Dictionary<string, string> GetOptions() => BuildOptions(GetEntries());

        /// <summary>То же, что <see cref="GetOptions"/>, но только постоянные товары</summary>
        internal static Dictionary<string, string> GetPermanentOptions() =>
            BuildOptions(GetEntries().FindAll(entry => entry.Kind == typeof(PermanentsGoods)));

        /// <summary>Товары, которые найдёт каталог; товары без guid не входят</summary>
        internal static List<OnlineGoods> GetCatalogGoods()
        {
            var goods = new List<OnlineGoods>();
            foreach (var entry in GetEntries())
                if (IsOption(entry))
                    goods.Add(AssetDatabase.LoadAssetAtPath<OnlineGoods>(entry.Path));
            return goods;
        }

        /// <summary>Лежит ли ассет внутри папки <c>Editor</c> на любой глубине</summary>
        /// <param name="path">Путь ассета от папки проекта; пустой — ассет не сохранён</param>
        internal static bool IsInEditorFolder(string path) => path.Contains("/Editor/");

        /// <summary>Лежит ли ассет внутри папки <c>Resources</c> на любой глубине</summary>
        /// <param name="path">Путь ассета от папки проекта</param>
        internal static bool IsInResources(string path) => path.Contains("/Resources/");

        /// <summary>Найдёт ли этот ассет каталог</summary>
        /// <param name="path">Путь ассета от папки проекта</param>
        internal static bool IsCatalogGoods(string path) => IsInResources(path) && !IsInEditorFolder(path);

        /// <summary>Все ассеты товаров проекта, вместе с вариантами изданий</summary>
        internal static List<Entry> GetEntries()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_entries != null && now - _entriesTime <= CacheLifetime)
                return _entries;

            var entries = new List<Entry>();
            foreach (var assetGuid in AssetDatabase.FindAssets(AssetFilter))
            {
                var path = AssetDatabase.GUIDToAssetPath(assetGuid);
                entries.Add(ToEntry(path, AssetDatabase.LoadAssetAtPath<OnlineGoods>(path)));
            }

            _entries = entries;
            _entriesTime = now;
            return _entries;
        }

        /// <summary>Описание ассета по его текущим данным, а не из хранимого списка</summary>
        /// <param name="path">Путь ассета от папки проекта; пустой — ассет не сохранён</param>
        /// <param name="goods">Товар</param>
        internal static Entry ToEntry(string path, OnlineGoods goods) =>
            new(path, goods.Name, goods.Guid, goods.GetType());

        private static Dictionary<string, string> BuildOptions(List<Entry> entries)
        {
            var labels = new Dictionary<string, int>();
            foreach (var entry in entries)
                if (IsOption(entry))
                    labels[ShortLabel(entry)] = labels.TryGetValue(ShortLabel(entry), out var count) ? count + 1 : 1;

            var options = new Dictionary<string, string>();
            foreach (var entry in entries)
                if (IsOption(entry))
                    options.Add(labels[ShortLabel(entry)] == 1 ? ShortLabel(entry) : $"{entry.Name} ({entry.Path})",
                        entry.Guid);
            return options;
        }

        private static bool IsOption(Entry entry) => IsCatalogGoods(entry.Path) && !string.IsNullOrEmpty(entry.Guid);

        private static string ShortLabel(Entry entry) => $"{entry.Name} ({Path.GetFileNameWithoutExtension(entry.Path)})";
    }
}
#endif
