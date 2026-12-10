using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Запись списка карусели: привязка ключа элемента к его префабу в том виде, как её задал разработчик.
    /// Ключ — имя элемента для команд, стартового выбора и текущего ключа карусели;
    /// префаб — шаблон экземпляров элемента (включая клоны зацикленного режима);
    /// иконка — необязательная картинка элемента для внешнего UI.
    /// </summary>
    /// <remarks>
    /// Запись ничего не проверяет: пустой и повторный ключ диагностирует карусель при построении.
    /// Имена полей — формат ассета.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class CarouselEntry
    {
        [SerializeField, Tooltip("Ключ элемента: непустой, уникальный в списке карусели.")]
        private string key;

        [SerializeField, Tooltip("Префаб элемента. На корне — RectTransform и DataStorage под сигналы карусели.")]
        private GameObject prefab;

        [SerializeField, Tooltip("Иконка элемента для внешнего UI (кнопки CarouselButtonsView). Необязательна.")]
        private Sprite icon;

        /// <summary>Ключ как задан в списке.</summary>
        internal string Key => key;

        /// <summary>Префаб как задан в списке.</summary>
        internal GameObject Prefab => prefab;

        /// <summary>Иконка как задана в списке; может быть <c>null</c>.</summary>
        internal Sprite Icon => icon;
    }
}
