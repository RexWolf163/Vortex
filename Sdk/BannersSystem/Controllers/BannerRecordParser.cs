using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Readers;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Разбор и проверка записи вида <see cref="Model.Content.BannerSetContent"/> (ТЗ 1.3): словарь → баннеры
    /// записи и порядок либо причина отказа всему набору.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Сначала проверки предикатами (ключи, обязательные поля, ссылки, <c>order</c>), затем чтение картинок —
    /// дорогая работа только для записи, прошедшей проверки.</item>
    /// <item>Картинки читаются у всех баннеров записи: сбой читателя на любом — отказ.</item>
    /// <item>При отказе и исключении объекты, созданные этим вызовом, уничтожаются. При успехе текстуры и спрайты
    /// баннеров принадлежат вызывающему.</item>
    /// <item>Лог не пишет: причину отказа возвращает.</item>
    /// </list>
    /// </remarks>
    internal static class BannerRecordParser
    {
        private sealed class Fields
        {
            internal string Sprite;
            internal string Hover;
            internal string Link;
        }

        /// <summary>Разобрать запись.</summary>
        /// <param name="entry">Строка записи кэша.</param>
        /// <param name="reader">Читатель картинок вида.</param>
        /// <param name="banners">Баннеры записи (порядок не задан); при отказе — <c>null</c>.</param>
        /// <param name="order">Ключи <c>order</c>; <c>null</c> — поля нет.</param>
        /// <param name="error">Причина отказа; при успехе — <c>null</c>.</param>
        internal static bool TryParse(string entry, BannerImageReader reader, out IReadOnlyList<Banner> banners,
            out IReadOnlyList<string> order, out string error)
        {
            banners = null;
            order = null;

            var dictionary = entry.DeserializeProperties<Dictionary<string, string>>();
            if (dictionary == null)
            {
                error = "запись не разбирается как словарь";
                return false;
            }

            if (!TryGroup(dictionary, out var groups, out var orderValue, out error))
                return false;
            if (groups.Count == 0)
            {
                error = "в записи нет ни одного баннера";
                return false;
            }
            if (!TryCheckOrder(orderValue, groups, out order, out error))
                return false;

            return TryRead(groups, reader, out banners, out error);
        }

        // Группировка по последней «.»: ключи без «.», кроме order, и неизвестные поля — игнор.
        private static bool TryGroup(Dictionary<string, string> dictionary, out Dictionary<string, Fields> groups,
            out string orderValue, out string error)
        {
            groups = new Dictionary<string, Fields>(StringComparer.Ordinal);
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
                if (!groups.TryGetValue(key, out var fields))
                    groups.Add(key, fields = new Fields());

                switch (pair.Key.Substring(separator + 1))
                {
                    case BannerEntryFormat.SpriteField:
                        fields.Sprite = pair.Value;
                        break;
                    case BannerEntryFormat.HoverField:
                        fields.Hover = pair.Value;
                        break;
                    case BannerEntryFormat.LinkField:
                        fields.Link = pair.Value;
                        break;
                }
            }

            foreach (var group in groups)
            {
                if (!Banner.IsValidKey(group.Key))
                {
                    error = $"ключ баннера «{group.Key}» пуст или содержит «{BannerEntryFormat.OrderSeparator}»";
                    return false;
                }

                if (group.Value.Sprite == null)
                {
                    error = $"у баннера «{group.Key}» нет поля .{BannerEntryFormat.SpriteField}";
                    return false;
                }

                if (group.Value.Link == null)
                {
                    error = $"у баннера «{group.Key}» нет поля .{BannerEntryFormat.LinkField}";
                    return false;
                }

                if (!Banner.IsValidLink(group.Value.Link))
                {
                    error = $"ссылка баннера «{group.Key}» «{group.Value.Link}» не абсолютный адрес http/https";
                    return false;
                }
            }

            return true;
        }

        // order: ключи через «,» без обрезки; повтор и ключ вне баннеров записи — отказ.
        private static bool TryCheckOrder(string orderValue, Dictionary<string, Fields> groups,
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

        // Чтение картинок всех баннеров; сбой или исключение — уничтожить созданное этим вызовом.
        private static bool TryRead(Dictionary<string, Fields> groups, BannerImageReader reader,
            out IReadOnlyList<Banner> banners, out string error)
        {
            banners = null;
            var created = new List<Object>();
            var result = new List<Banner>(groups.Count);
            var success = false;
            try
            {
                foreach (var group in groups)
                {
                    if (!TryReadSprite(reader, group.Key, BannerEntryFormat.SpriteField, group.Value.Sprite, created,
                            out var image, out error))
                        return false;

                    Sprite hover = null;
                    if (group.Value.Hover != null && !TryReadSprite(reader, group.Key, BannerEntryFormat.HoverField,
                            group.Value.Hover, created, out hover, out error))
                        return false;

                    result.Add(new Banner(group.Key, image, hover, group.Value.Link));
                }

                banners = result;
                error = null;
                success = true;
                return true;
            }
            finally
            {
                if (!success)
                    foreach (var obj in created)
                        Object.Destroy(obj);
            }
        }

        private static bool TryReadSprite(BannerImageReader reader, string key, string field, string value,
            List<Object> created, out Sprite sprite, out string error)
        {
            sprite = null;
            if (!reader.TryRead(value, out var texture, out var readError))
            {
                error = $"картинка .{field} баннера «{key}» не прочитана: {readError}";
                return false;
            }

            // Текстура учтена до создания спрайта: исключение Sprite.Create не оставит её без владельца.
            created.Add(texture);
            sprite = texture.CreateSprite();
            created.Add(sprite);
            error = null;
            return true;
        }
    }
}
