using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Подмена превью одной карточки в одном виджете галереи: имя записи карточки и картинка, которую виджет показывает
    /// на плитке вместо превью карточки.
    /// </summary>
    /// <remarks>
    /// Тип только хранит пару. Какую подмену применить, что делать с повторами карточки и пустой картинкой — решает
    /// виджет; что имя действительно принадлежит карточке, тип не проверяет.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class CardPreviewOverride
    {
        [SerializeField, ValueSelector("$GetCardNames"),
         Tooltip("Карточка (имя записи), у которой в этой галерее подменяется превью")]
        private string cardName;

        [SerializeField, Tooltip("Превью, которое галерея показывает на плитке вместо превью карточки")]
        private Sprite preview;

        /// <summary>Имя записи карточки.</summary>
        internal string CardName => cardName;

        /// <summary>Превью, показываемое вместо превью карточки.</summary>
        internal Sprite Preview => preview;

#if UNITY_EDITOR
        /// <summary>Имена карточек галереи в проекте — источник выпадающего списка поля карточки.</summary>
        private string[] GetCardNames() => GalleryCardPresets.GetNames();
#endif
    }
}
