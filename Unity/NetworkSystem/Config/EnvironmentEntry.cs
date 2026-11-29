using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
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

        [SerializeField, Tooltip("Адреса хостов этого окружения: имя из общего списка хостов → адрес.")]
        private HostEntry[] hosts = new HostEntry[0];

        /// <summary>Ключ окружения: читает ассет для списка активного окружения.</summary>
        internal string Key => key;

        /// <summary>Собрать окружение ядра из ключа и пар этого элемента.</summary>
        internal NetworkEnvironment ToEnvironment() =>
            new(key, hosts.Select(host => new KeyValuePair<string, string>(host.Name, host.Address)));

#if UNITY_EDITOR
        /// <summary>
        /// Ошибки состава хостов относительно общего списка: пустое окружение, пара без имени, повтор имени,
        /// имя не из списка, пустой адрес, нет адреса для имени из списка.
        /// </summary>
        /// <param name="hostNames">Общий список имён хостов ассета.</param>
        /// <param name="label">Подпись окружения в сообщениях.</param>
        /// <param name="errors">Куда добавить сообщения.</param>
        internal void CollectHostErrors(IReadOnlyCollection<string> hostNames, string label, List<string> errors)
        {
            if (hosts.Length == 0)
            {
                errors.Add($"{label}: пустое окружение — нет адресов хостов.");
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var host in hosts)
            {
                if (string.IsNullOrEmpty(host.Name))
                {
                    errors.Add($"{label}: адрес без имени хоста.");
                    continue;
                }

                if (!seen.Add(host.Name))
                    errors.Add($"{label}: хост «{host.Name}» повторяется.");
                else if (!hostNames.Contains(host.Name))
                    errors.Add($"{label}: хоста «{host.Name}» нет в общем списке.");
                if (string.IsNullOrEmpty(host.Address))
                    errors.Add($"{label}: у хоста «{host.Name}» пустой адрес.");
            }

            foreach (var name in hostNames)
                if (!string.IsNullOrEmpty(name) && !seen.Contains(name))
                    errors.Add($"{label}: нет адреса хоста «{name}».");
        }

        /// <summary>
        /// Ошибки http-адресов: адрес хоста со схемой http, который не покрывает ни одна маска из списка
        /// разрешённых http-хостов. Запросы к такому хосту ядро отклонит при запуске. Адрес сверяется в том же
        /// нормализованном виде, что и в ядре (<c>UrlBuildController.Resolve</c>): схема, хост строчными, порт не
        /// по умолчанию, путь без параметров. Неразобранные адреса пропускаются — их отклонит проверка ядра.
        /// </summary>
        /// <param name="allowedHttpHosts">Валидные маски разрешённых http-хостов.</param>
        /// <param name="label">Подпись окружения в сообщениях.</param>
        /// <param name="errors">Куда добавить сообщения.</param>
        internal void CollectHttpErrors(IReadOnlyCollection<Mask> allowedHttpHosts, string label, List<string> errors)
        {
            foreach (var host in hosts)
            {
                if (string.IsNullOrEmpty(host.Address) || !UrlController.TryParseInput(host.Address, out var uri)
                                                       || uri.Scheme != Uri.UriSchemeHttp)
                    continue;

                var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port.ToString(CultureInfo.InvariantCulture);
                var maskInput = uri.Scheme + "://" + uri.Host.ToLowerInvariant() + port + uri.AbsolutePath;
                if (!allowedHttpHosts.Any(mask => mask.IsMatch(maskInput)))
                    errors.Add($"{label}: http-адрес хоста «{host.Name}» ({host.Address}) не покрыт ни одной " +
                               "записью «Защита → разрешённые http-хосты» — запросы к нему упадут при запуске.");
            }
        }

        /// <summary>
        /// Добавить в конец пары с пустым адресом для имён общего списка, которых в окружении нет.
        /// Лишние имена не удаляются. Возвращает, изменилось ли окружение.
        /// </summary>
        internal bool AddMissingHosts(IEnumerable<string> hostNames)
        {
            var missing = hostNames
                .Where(name => !string.IsNullOrEmpty(name) && hosts.All(host => host.Name != name))
                .Distinct(StringComparer.Ordinal)
                .Select(name => new HostEntry(name))
                .ToArray();
            if (missing.Length == 0)
                return false;

            hosts = hosts.Concat(missing).ToArray();
            return true;
        }
#endif
    }
}
