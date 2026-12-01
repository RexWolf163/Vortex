using System;
using Vortex.Core.Extensions.LogicExtensions;

namespace Vortex.Sdk.BannersSystem.Readers
{
    /// <summary>
    /// Читатель картинок по умолчанию: значение поля картинки записи — base64 байтов PNG/JPG (тот же формат, что пишет
    /// <c>TextureProvider</c> ResourceSync).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Префикс <c>data:</c>, сжатие и обрезка пробелов по краям не поддерживаются. Формат картинки проверяет
    /// декодирование базы, а не этот читатель.</item>
    /// <item>Новая форма значения добавляется наследником этого класса: он разбирает свою форму, а прочие значения
    /// передаёт <c>base.TryGetBytes</c>.</item>
    /// <item>Тип хранится в ассете по полному имени: переименование и перенос — только с <c>[MovedFrom]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public class Base64BannerImageReader : BannerImageReader
    {
        /// <summary>Создать читатель (вызывается сериализацией Unity и инициализатором поля пресета).</summary>
        public Base64BannerImageReader()
        {
        }

        /// <inheritdoc/>
        /// <remarks>Разбор значения — общий: <see cref="StringExtFile.TryGetFile"/>.</remarks>
        protected override bool TryGetBytes(string value, out byte[] bytes, out string error) =>
            value.TryGetFile(out bytes, out error);
    }
}
