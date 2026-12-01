using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Attributes;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Пара «имя хоста → адрес» одного окружения в ассете настроек связи. Имя выбирается из общего списка
    /// хостов ассета.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class HostEntry
    {
        [SerializeField, HorizontalGroup, LabelText("Хост"), HostField]
        private string name;

        [SerializeField, HorizontalGroup, HideLabel, DisableIf(nameof(disabled))]
        private string address;

        [SerializeField, HorizontalGroup(Width = 60), LabelText("Выкл"), LabelWidth(30),
         Tooltip("Хост выключен в этом окружении: запросы к нему не отправляются и сразу завершаются итогом " +
                 "HostDisabled. Адрес не используется и не проверяется.")]
        private bool disabled;

        /// <summary>Пустая пара: значения задаются в инспекторе.</summary>
        public HostEntry()
        {
        }

        /// <summary>Пара с именем и пустым адресом — для синхронизации окружений с общим списком хостов.</summary>
        internal HostEntry(string name) => this.name = name;

        /// <summary>Имя хоста: по нему запрос выбирает адрес.</summary>
        public string Name => name;

        /// <summary>Адрес хоста в этом окружении.</summary>
        public string Address => address;

        /// <summary>Хост выключен в этом окружении: запросы к нему не отправляются.</summary>
        public bool Disabled => disabled;
    }
}
