using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>Пара «имя хоста → адрес» одного окружения в ассете настроек связи.</summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class HostEntry
    {
        [SerializeField, HorizontalGroup, LabelText("Хост")]
        private string name;

        [SerializeField, HorizontalGroup, HideLabel]
        private string address;

        /// <summary>Имя хоста: по нему запрос выбирает адрес.</summary>
        public string Name => name;

        /// <summary>Адрес хоста в этом окружении.</summary>
        public string Address => address;
    }
}
