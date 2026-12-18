using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Readers;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Чтение разрешённой копии записи в баннеры показа: проверка по схеме (<see cref="BannerRecordParser"/>, форма
    /// показа), затем картинки всех баннеров через читатель вида — текстуры и спрайты.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Сначала проверки, затем чтение картинок: дорогая работа только для записи, прошедшей проверку.</item>
    /// <item>Картинки читаются у всех баннеров записи: сбой читателя на любом — отказ всей записи.</item>
    /// <item>При отказе и исключении объекты, созданные этим вызовом, уничтожаются. При успехе текстуры и спрайты
    /// баннеров принадлежат вызывающему.</item>
    /// <item>Лог не пишет: причину отказа возвращает.</item>
    /// </list>
    /// </remarks>
    internal static class BannerRecordReader
    {
        /// <summary>Прочитать запись.</summary>
        /// <param name="entry">Строка разрешённой копии записи.</param>
        /// <param name="reader">Читатель картинок вида.</param>
        /// <param name="banners">Баннеры записи (порядок не задан); при отказе — <c>null</c>.</param>
        /// <param name="order">Ключи <c>order</c>; <c>null</c> — поля нет.</param>
        /// <param name="error">Причина отказа; при успехе — <c>null</c>.</param>
        internal static bool TryRead(string entry, BannerImageReader reader, out IReadOnlyList<Banner> banners,
            out IReadOnlyList<string> order, out string error)
        {
            banners = null;
            order = null;
            if (!BannerRecordParser.TryParse(entry, false, out var record, out error))
                return false;

            order = record.Order;
            return TryReadImages(record.Groups, reader, out banners, out error);
        }

        // Чтение картинок всех баннеров; сбой или исключение — уничтожить созданное этим вызовом.
        private static bool TryReadImages(IReadOnlyList<BannerRecordParser.Group> groups, BannerImageReader reader,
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
                    if (!TryReadSprite(reader, group.Key, BannerEntryFormat.SpriteField, group.Sprite, created,
                            out var image, out error))
                        return false;

                    Sprite hover = null;
                    if (group.Hover != null && !TryReadSprite(reader, group.Key, BannerEntryFormat.HoverField,
                            group.Hover, created, out hover, out error))
                        return false;

                    result.Add(new Banner(group.Key, image, hover, group.Link));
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
