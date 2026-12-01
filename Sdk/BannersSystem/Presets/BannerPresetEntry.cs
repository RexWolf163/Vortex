using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Model;

namespace Vortex.Sdk.BannersSystem.Presets
{
    /// <summary>
    /// Баннер дефолтного набора в пресете: ключ, основная картинка, картинка при наведении (необязательна), ссылка.
    /// </summary>
    /// <remarks>Имена полей — формат ассета.</remarks>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class BannerPresetEntry
    {
        [SerializeField, Tooltip("Ключ баннера: непустой, без «,».")]
        private string key;

        [SerializeField, Tooltip("Основная картинка — обязательна.")]
        private Sprite image;

        [SerializeField, Tooltip("Картинка при наведении. Пусто — при наведении основная.")]
        private Sprite hover;

        [SerializeField, Tooltip("Ссылка перехода: абсолютный адрес http/https.")]
        private string link;

        /// <summary>Ключ как задан в пресете.</summary>
        internal string Key => key;

        /// <summary>Основная картинка как задана в пресете.</summary>
        internal Sprite Image => image;

        /// <summary>Картинка при наведении как задана в пресете (может быть пустой).</summary>
        internal Sprite Hover => hover;

        /// <summary>Ссылка как задана в пресете.</summary>
        internal string Link => link;

        /// <summary>
        /// Собрать модель баннера. Вызывать для проверенного элемента: на неверных данных конструктор
        /// <see cref="Banner"/> бросает исключение (fail-fast).
        /// </summary>
        internal Banner ToBanner() => new(key, image, hover, link);
    }
}
