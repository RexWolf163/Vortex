using System;
using UnityEngine.Scripting;
using Vortex.Sdk.GallerySystem;
using Vortex.Unity.CutsceneSystem.Bus;

namespace Vortex.NaniExtensions.GalleryStoriesSystem.Comparers
{
    /// <summary>
    /// Порядок карточек как в индексе оркестратора катсцен: по месту записи, ключ которой равен имени карточки
    /// (<see cref="IGalleryCard.Name"/> — у сюжетной карточки это ключ катсцены). Порядок читается с шины
    /// (<see cref="CutsceneBus.IndexOf"/>) — его публикует оркестратор, занявший слот.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Цепочка сравнения: карточки из индекса — по месту записи; карточки, которых в индексе нет, — после них; внутри
    /// одного места и среди отсутствующих — имя посимвольно. Имена карточек уникальны, поэтому порядок полный.
    /// </para>
    /// <para>
    /// Слот шины пуст (оркестратора на сцене нет или он выключен) — все карточки считаются отсутствующими, порядок по
    /// имени.
    /// </para>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class GalleryCardSortByOrchestrator : IGalleryCardComparer
    {
        /// <inheritdoc />
        public int Compare(IGalleryCard x, IGalleryCard y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            var result = Rank(x).CompareTo(Rank(y));
            if (result != 0) return result;

            return string.CompareOrdinal(x.Name, y.Name);
        }

        // Место в индексе; отсутствующие — после всех
        private static int Rank(IGalleryCard card)
        {
            var index = CutsceneBus.IndexOf(card.Name);
            return index < 0 ? int.MaxValue : index;
        }
    }
}
