using System;
using System.Collections.Generic;
using System.Linq;

namespace Vortex.Core.NetworkSystem.Model
{
    /// <summary>Одно окружение: ключ, адреса хостов «имя → адрес» и выключенные в нём хосты.</summary>
    public sealed class NetworkEnvironment
    {
        private readonly KeyValuePair<string, string>[] _hosts;
        private readonly HashSet<string> _disabledHosts;

        /// <summary>Ключ окружения.</summary>
        public string Key { get; }

        /// <summary>
        /// Адреса хостов «имя → адрес» в порядке задания. Список, а не словарь: повтор имени — ошибка
        /// конфигурации, её находит проверка настроек.
        /// </summary>
        public IReadOnlyList<KeyValuePair<string, string>> Hosts => _hosts;

        /// <summary>
        /// Имена хостов, выключенных в этом окружении: запрос к ним не отправляется и сразу завершается итогом
        /// <see cref="Enums.QueryOutcome.HostDisabled"/>. Адрес выключенного хоста не проверяется.
        /// </summary>
        public IReadOnlyCollection<string> DisabledHosts => _disabledHosts;

        /// <summary>Создать окружение без выключенных хостов.</summary>
        /// <param name="key">Ключ окружения.</param>
        /// <param name="hosts">Адреса хостов «имя → адрес»; список копируется.</param>
        public NetworkEnvironment(string key, IEnumerable<KeyValuePair<string, string>> hosts)
            : this(key, hosts, Enumerable.Empty<string>())
        {
        }

        /// <summary>Создать окружение.</summary>
        /// <param name="key">Ключ окружения.</param>
        /// <param name="hosts">Адреса хостов «имя → адрес»; список копируется.</param>
        /// <param name="disabledHosts">Имена хостов, выключенных в окружении; копируются.</param>
        public NetworkEnvironment(string key, IEnumerable<KeyValuePair<string, string>> hosts,
            IEnumerable<string> disabledHosts)
        {
            Key = key;
            _hosts = hosts.ToArray();
            _disabledHosts = new HashSet<string>(disabledHosts, StringComparer.Ordinal);
        }

        /// <summary>Выключен ли хост с этим именем в окружении.</summary>
        public bool IsHostDisabled(string hostName) => _disabledHosts.Contains(hostName);
    }
}
