using System;
using UnityEngine.Scripting;
using Vortex.Core.LocalizationSystem;

namespace Vortex.Sdk.GallerySystem.Comparers
{
    /// <summary>
    /// Порядок карточек по имени записи после перевода на язык, выбранный в локализации Vortex (не по культуре
    /// системы). Если перевода нет — ключа нет в локализации, перевод пуст или состоит из пробелов, — берётся исходное
    /// имя (<see cref="IGalleryCard.Name"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Перевод берётся в момент сравнения (<see cref="StringExt.TryTranslate"/>). Смена языка уже упорядоченный список
    /// не переупорядочивает; пока переводы загружаются, в том числе после смены языка, часть ключей берётся по исходным
    /// именам. Разметка rich-text в переводе
    /// участвует в сравнении как текст.
    /// </para>
    /// <para>
    /// Цепочка сравнения и ограничения — те же, что у <see cref="GalleryCardSortByName"/>: ключ без учёта регистра по
    /// инвариантной культуре → тот же ключ посимвольно → исходное имя посимвольно (переводы разных карточек могут
    /// совпасть, имена — нет).
    /// </para>
    /// </remarks>
    /// <seealso cref="GalleryCardSortByName"/>
    [Serializable, Preserve]
    public sealed class GalleryCardSortByTranslatedName : IGalleryCardComparer
    {
        /// <inheritdoc />
        public int Compare(IGalleryCard x, IGalleryCard y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            var keyX = Key(x.Name);
            var keyY = Key(y.Name);

            var result = string.Compare(keyX, keyY, StringComparison.InvariantCultureIgnoreCase);
            if (result != 0) return result;

            result = string.CompareOrdinal(keyX, keyY);
            if (result != 0) return result;

            return string.CompareOrdinal(x.Name, y.Name);
        }

        /// <summary>Ключ сортировки: перевод имени или, если перевода нет, исходное имя.</summary>
        private static string Key(string name)
        {
            if (name == null) return null;

            var translated = name.TryTranslate();
            return string.IsNullOrWhiteSpace(translated) ? name : translated;
        }
    }
}
