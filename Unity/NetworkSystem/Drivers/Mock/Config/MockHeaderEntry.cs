#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Пара «имя заголовка → значение» в ответе реакции мока. Заголовки запроса по умолчанию — другой
    /// элемент, из ассета настроек связи.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class MockHeaderEntry
    {
        [SerializeField, HorizontalGroup, LabelText("Заголовок")]
        private string name;

        [SerializeField, HorizontalGroup, HideLabel]
        private string value;

        /// <summary>Имя заголовка.</summary>
        public string Name => name;

        /// <summary>Значение заголовка.</summary>
        public string Value => value;
    }
}
#endif
