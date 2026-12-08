using System;
using UnityEngine.Scripting;

namespace Vortex.Sdk.GallerySystem.Comparers
{
    /// <summary>
    /// Порядок карточек по имени записи до перевода (<see cref="IGalleryCard.Name"/>). Не зависит ни от языка игры, ни
    /// от культуры системы.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Цепочка сравнения: имя без учёта регистра по инвариантной культуре → то же имя посимвольно. Посимвольная ступень
    /// нужна потому, что культурное сравнение признаёт равными разные строки (регистр, игнорируемые символы); имена
    /// карточек уникальны, поэтому порядок полный.
    /// </para>
    /// <para>
    /// Инвариантная культура, а не текущая: текущая культура — это культура операционной системы, а не язык игры.
    /// </para>
    /// <para>
    /// Ограничения: языки со своими правилами сортировки (турецкий, шведский, китайский, японский, корейский)
    /// упорядочиваются не по своим правилам; числа сравниваются как текст («CG 10» раньше «CG 2»).
    /// </para>
    /// </remarks>
    /// <seealso cref="GalleryCardSortByTranslatedName"/>
    [Serializable, Preserve]
    public sealed class GalleryCardSortByName : IGalleryCardComparer
    {
        /// <inheritdoc />
        public int Compare(IGalleryCard x, IGalleryCard y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            var result = string.Compare(x.Name, y.Name, StringComparison.InvariantCultureIgnoreCase);
            if (result != 0) return result;

            return string.CompareOrdinal(x.Name, y.Name);
        }
    }
}
