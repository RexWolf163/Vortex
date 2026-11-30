using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Unity.MaskSystem;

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
        /// Ошибки http-адресов: хост со схемой http, к которому ни одна маска из списка разрешённых http-хостов
        /// не пропустит ни одного запроса. Ошибка выдаётся, только когда это доказано:
        /// <list type="bullet">
        /// <item><see cref="UrlMask"/> сверяется по схеме, хосту и порту адреса хоста. Путь не сверяется: путь
        /// задаёт запрос, и маска с путём (например, префикс <c>/test</c>) пропускает часть запросов к хосту —
        /// какие именно, решается при запуске запроса;</item>
        /// <item>маска другого вида (регулярное выражение, сравнение строк) по частям адреса не разбирается и
        /// считается возможно покрывающей.</item>
        /// </list>
        /// Неразобранные адреса пропускаются — их отклонит проверка ядра.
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

                if (!allowedHttpHosts.Any(mask => MayCover(mask, uri)))
                    errors.Add($"{label}: http-адрес хоста «{host.Name}» ({host.Address}) не покрыт ни одной " +
                               "записью «Защита → разрешённые http-хосты» по схеме, хосту и порту — " +
                               "запросы к нему упадут при запуске.");
            }
        }

        // Может ли маска пропустить хоть один запрос к хосту: у маски адреса — совпадение схемы, хоста и порта
        // (путь задаёт запрос); маску другого вида по частям адреса не разобрать — считается возможно покрывающей.
        // Настройка маски адреса проверяется здесь заново, а не через Validate(): маска запоминает результат
        // проверки до OnValueChanged инспектора, и после Undo он может быть устаревшим. Невалидная маска не
        // покрывает — её отклонит проверка ядра при подключении драйвера.
        private static bool MayCover(Mask mask, Uri hostUri)
        {
            if (mask is not UrlMask url)
                return true;

            var validation = UrlController.FirstInvalid(
                UrlController.ValidateScheme(url.SchemeMode, url.Schemes),
                UrlController.ValidateHost(url.HostMode, url.Host),
                UrlController.ValidatePort(url.PortMode, url.Port),
                UrlController.ValidatePath(url.PathMode, url.Path));
            if (!validation.IsValid)
                return false;

            return UrlController.IsSchemeMatch(hostUri, url.SchemeMode, url.Schemes)
                   && UrlController.IsHostMatch(hostUri, url.HostMode,
                       url.HostMode == HostCheckMode.Any ? null : UrlController.ToIdnHost(url.Host))
                   && UrlController.IsPortMatch(hostUri, url.PortMode, url.Port);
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
