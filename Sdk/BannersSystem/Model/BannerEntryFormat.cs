namespace Vortex.Sdk.BannersSystem.Model
{
    /// <summary>
    /// Имена и разделители словаря записи вида <see cref="Content.BannerSetContent"/>. Сама схема описана у вида.
    /// </summary>
    internal static class BannerEntryFormat
    {
        /// <summary>Поле основной картинки: <c>&lt;ключ&gt;.sprite</c>.</summary>
        internal const string SpriteField = "sprite";

        /// <summary>Поле картинки при наведении: <c>&lt;ключ&gt;.hover</c>.</summary>
        internal const string HoverField = "hover";

        /// <summary>Поле ссылки: <c>&lt;ключ&gt;.link</c>.</summary>
        internal const string LinkField = "link";

        /// <summary>Служебный ключ порядка показа.</summary>
        internal const string OrderKey = "order";

        /// <summary>Разделитель ключа баннера и поля; ключ баннера — всё до последнего разделителя.</summary>
        internal const char FieldSeparator = '.';

        /// <summary>Разделитель ключей в значении <see cref="OrderKey"/>; в ключе баннера запрещён.</summary>
        internal const char OrderSeparator = ',';
    }
}
