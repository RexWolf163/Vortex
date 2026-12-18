using System;
using Vortex.Core.MaskSystem;

namespace Vortex.Sdk.BannersSystem.Model
{
    /// <summary>
    /// Формат записи вида <see cref="Content.BannerSetContent"/>: имена и разделители словаря и правила годности
    /// ключа баннера и адреса. Сама схема описана у вида.
    /// </summary>
    /// <remarks>
    /// Правила годности (<see cref="IsValidKey"/>, <see cref="IsValidLink"/>) — единый источник для разбора записи,
    /// конструктора <see cref="Banner"/> и самопроверки пресета.
    /// </remarks>
    internal static class BannerEntryFormat
    {
        /// <summary>Поле основной картинки: <c>&lt;ключ&gt;.sprite</c>.</summary>
        internal const string SpriteField = "sprite";

        /// <summary>Поле картинки при наведении: <c>&lt;ключ&gt;.hover</c>.</summary>
        internal const string HoverField = "hover";

        /// <summary>Поле ссылки: <c>&lt;ключ&gt;.link</c>.</summary>
        internal const string LinkField = "link";

        /// <summary>
        /// Поле версии баннера: <c>&lt;ключ&gt;.version</c> — необязательная непрозрачная строка; нет поля — пустая
        /// строка (подставляет разбор записи).
        /// </summary>
        internal const string VersionField = "version";

        /// <summary>Служебный ключ порядка показа.</summary>
        internal const string OrderKey = "order";

        /// <summary>Разделитель ключа баннера и поля; ключ баннера — всё до последнего разделителя.</summary>
        internal const char FieldSeparator = '.';

        /// <summary>Разделитель ключей в значении <see cref="OrderKey"/>; в ключе баннера запрещён.</summary>
        internal const char OrderSeparator = ',';

        /// <summary>Ключ баннера годен: непустой и без разделителя порядка.</summary>
        internal static bool IsValidKey(string key) => !string.IsNullOrEmpty(key) && key.IndexOf(OrderSeparator) < 0;

        /// <summary>Адрес годен: абсолютный адрес со схемой <c>http</c> или <c>https</c>.</summary>
        internal static bool IsValidLink(string link)
        {
            if (string.IsNullOrEmpty(link) || !UrlController.TryParseInput(link, out var uri))
                return false;
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
