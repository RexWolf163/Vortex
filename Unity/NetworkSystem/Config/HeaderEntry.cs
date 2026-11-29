using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>Пара «заголовок → значение» в ассете настроек связи.</summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class HeaderEntry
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
