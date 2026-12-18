using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.BannersSystem.Model;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Схема записи вида <see cref="Model.Content.BannerSetContent"/>: проверка строки записи и разбор до групп
    /// баннеров, порядка и словаря. Две формы одной схемы — для показа (разрешённая копия: картинки — ссылки
    /// <c>rsfile:</c>) и манифест (картинки — полные адреса). Отказ — причина отказа всей записи.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Проверки (ключи, обязательные поля, ссылки, <c>order</c>) общие для обеих форм; манифест дополнительно
    /// требует годные адреса картинок (<see cref="BannerEntryFormat.IsValidLink"/>): <c>.sprite</c> и <c>.hover</c>,
    /// если поле есть.</item>
    /// <item>Картинки не читаются и ключи файлов не строятся: это работа показа (<see cref="BannerRecordReader"/>) и
    /// синхронизации (<see cref="BannerManifest"/>).</item>
    /// <item>Лог не пишет: причину отказа возвращает.</item>
    /// </list>
    /// </remarks>
    internal static class BannerRecordParser
    {
        /// <summary>Поля одного баннера записи в исходном виде.</summary>
        internal sealed class Group
        {
            /// <summary>Ключ баннера — всё до последнего разделителя поля.</summary>
            internal string Key { get; }

            /// <summary>Значение <c>.sprite</c>.</summary>
            internal string Sprite { get; set; }

            /// <summary>Значение <c>.hover</c>; <c>null</c> — поля нет.</summary>
            internal string Hover { get; set; }

            /// <summary>Значение <c>.link</c>.</summary>
            internal string Link { get; set; }

            /// <summary>Значение <c>.version</c>; нет поля — пустая строка.</summary>
            internal string Version { get; set; } = string.Empty;

            internal Group(string key) => Key = key;
        }

        /// <summary>Запись, прошедшая проверку схемы.</summary>
        internal sealed class Record
        {
            /// <summary>Словарь записи как прочитан.</summary>
            internal IReadOnlyDictionary<string, string> Fields { get; }

            /// <summary>Группы баннеров в порядке словаря (не меньше одной).</summary>
            internal IReadOnlyList<Group> Groups { get; }

            /// <summary>Ключи <c>order</c>; <c>null</c> — поля нет.</summary>
            internal IReadOnlyList<string> Order { get; }

            internal Record(IReadOnlyDictionary<string, string> fields, IReadOnlyList<Group> groups,
                IReadOnlyList<string> order)
            {
                Fields = fields;
                Groups = groups;
                Order = order;
            }
        }

        /// <summary>Проверить строку записи по схеме и разобрать её.</summary>
        /// <param name="entry">Строка записи.</param>
        /// <param name="manifest">Форма манифеста: адреса картинок обязаны быть годными адресами.</param>
        /// <param name="record">Разобранная запись; при отказе — <c>null</c>.</param>
        /// <param name="error">Причина отказа; при успехе — <c>null</c>.</param>
        internal static bool TryParse(string entry, bool manifest, out Record record, out string error)
        {
            record = null;
            var dictionary = entry.DeserializeProperties<Dictionary<string, string>>();
            if (dictionary == null)
            {
                error = "запись не разбирается как словарь";
                return false;
            }

            if (!TryGroup(dictionary, manifest, out var groups, out var orderValue, out error))
                return false;
            if (groups.Count == 0)
            {
                error = "в записи нет ни одного баннера";
                return false;
            }

            if (!TryCheckOrder(orderValue, groups, out var order, out error))
                return false;

            record = new Record(dictionary, new List<Group>(groups.Values), order);
            return true;
        }

        // Группировка по последней «.»: ключи без «.», кроме order, и неизвестные поля — игнор. Манифест — ещё адреса
        // картинок (.hover — если поле есть).
        private static bool TryGroup(Dictionary<string, string> dictionary, bool manifest,
            out Dictionary<string, Group> groups, out string orderValue, out string error)
        {
            groups = new Dictionary<string, Group>(StringComparer.Ordinal);
            orderValue = null;
            error = null;

            foreach (var pair in dictionary)
            {
                if (pair.Key == BannerEntryFormat.OrderKey)
                {
                    orderValue = pair.Value;
                    continue;
                }

                var separator = pair.Key.LastIndexOf(BannerEntryFormat.FieldSeparator);
                if (separator < 0)
                    continue;

                var key = pair.Key.Substring(0, separator);
                if (!groups.TryGetValue(key, out var group))
                    groups.Add(key, group = new Group(key));

                switch (pair.Key.Substring(separator + 1))
                {
                    case BannerEntryFormat.SpriteField:
                        group.Sprite = pair.Value;
                        break;
                    case BannerEntryFormat.HoverField:
                        group.Hover = pair.Value;
                        break;
                    case BannerEntryFormat.LinkField:
                        group.Link = pair.Value;
                        break;
                    case BannerEntryFormat.VersionField:
                        group.Version = pair.Value ?? string.Empty;
                        break;
                }
            }

            foreach (var group in groups.Values)
            {
                if (!BannerEntryFormat.IsValidKey(group.Key))
                {
                    error = $"ключ баннера «{group.Key}» пуст или содержит «{BannerEntryFormat.OrderSeparator}»";
                    return false;
                }

                if (group.Sprite == null)
                {
                    error = $"у баннера «{group.Key}» нет поля .{BannerEntryFormat.SpriteField}";
                    return false;
                }

                if (group.Link == null)
                {
                    error = $"у баннера «{group.Key}» нет поля .{BannerEntryFormat.LinkField}";
                    return false;
                }

                if (!BannerEntryFormat.IsValidLink(group.Link))
                {
                    error = $"ссылка баннера «{group.Key}» «{group.Link}» не абсолютный адрес http/https";
                    return false;
                }

                if (!manifest)
                    continue;

                if (!BannerEntryFormat.IsValidLink(group.Sprite))
                {
                    error = $"адрес .{BannerEntryFormat.SpriteField} баннера «{group.Key}» «{group.Sprite}» " +
                            "не абсолютный адрес http/https";
                    return false;
                }

                if (group.Hover != null && !BannerEntryFormat.IsValidLink(group.Hover))
                {
                    error = $"адрес .{BannerEntryFormat.HoverField} баннера «{group.Key}» «{group.Hover}» " +
                            "не абсолютный адрес http/https";
                    return false;
                }
            }

            return true;
        }

        // order: ключи через «,» без обрезки; повтор и ключ вне баннеров записи — отказ.
        private static bool TryCheckOrder(string orderValue, Dictionary<string, Group> groups,
            out IReadOnlyList<string> order, out string error)
        {
            order = null;
            error = null;
            if (orderValue == null)
                return true;

            var keys = orderValue.Split(BannerEntryFormat.OrderSeparator);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (!seen.Add(key))
                {
                    error = $"ключ «{key}» в {BannerEntryFormat.OrderKey} повторяется";
                    return false;
                }

                if (!groups.ContainsKey(key))
                {
                    error = $"ключ «{key}» в {BannerEntryFormat.OrderKey} не соответствует ни одному баннеру записи";
                    return false;
                }
            }

            order = keys;
            return true;
        }
    }
}
