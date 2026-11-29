using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Одно окружение в ассете настроек связи: ключ и список пар «имя хоста → адрес».
    /// Отдаёт окружение в виде данных ядра.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class EnvironmentEntry
    {
        [SerializeField, Tooltip("Ключ окружения — по нему выбирается активное.")]
        private string key;

        [SerializeField, Tooltip("Адреса хостов этого окружения: имя → адрес.")]
        private HostEntry[] hosts = new HostEntry[0];

        /// <summary>Ключ окружения: читает ассет для списка активного окружения.</summary>
        internal string Key => key;

        /// <summary>Собрать окружение ядра из ключа и пар этого элемента.</summary>
        internal NetworkEnvironment ToEnvironment() =>
            new(key, hosts.Select(host => new KeyValuePair<string, string>(host.Name, host.Address)));
    }
}
