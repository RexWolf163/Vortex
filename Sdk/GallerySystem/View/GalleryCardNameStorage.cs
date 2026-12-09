using System;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Хранилище данных с карточкой галереи, заданной именем записи: <see cref="GetData{T}"/> отдаёт карточку базы
    /// (<see cref="IGalleryCard"/>) с именем <see cref="cardName"/>. Источник карточки для
    /// <see cref="GalleryCardMarkHandler"/> там, где карточку не выбирают по ходу игры, а она известна заранее, —
    /// например, на контенте катсцены.
    /// </summary>
    /// <remarks>
    /// Карточка ищется в базе при каждом запросе, посимвольным сравнением имени. Имя пустое или карточки с ним в базе
    /// нет — <c>null</c>. Имя задаётся в инспекторе и по ходу игры не меняется, поэтому <see cref="OnUpdateLink"/> не
    /// рассылается.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class GalleryCardNameStorage : MonoBehaviour, IDataStorage
    {
        [SerializeField, ValueSelector("$GetCardNames"),
         Tooltip("Карточка галереи (имя записи), которую отдаёт хранилище.")]
        private string cardName;

        /// <summary>Не рассылается: имя карточки по ходу игры не меняется</summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <summary>Карточка базы с именем <see cref="cardName"/> нужного типа; нет такой — null</summary>
        public T GetData<T>() where T : class => FindCard() as T;

        private IGalleryCard FindCard()
        {
            if (string.IsNullOrEmpty(cardName))
                return null;

            foreach (var record in Database.GetRecords(typeof(IGalleryCard)))
                if (record is IGalleryCard card && string.Equals(card.Name, cardName, StringComparison.Ordinal))
                    return card;

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Имена карточек галереи в проекте — источник выпадающего списка поля карточки.</summary>
        private string[] GetCardNames() => GalleryCardPresets.GetNames();
#endif
    }
}
