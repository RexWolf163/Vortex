using System;
using System.Collections.Generic;
using System.Globalization;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Сборка адреса запроса: основа из активного окружения или полный URL, путь, параметры с форматированием
    /// и экранированием; проверки адреса при запуске; нормализованный вид для масок.
    /// </summary>
    /// <remarks>Ошибка в адресе — ошибка программиста или конфигурации: fast-fail.</remarks>
    internal static class UrlBuildController
    {
        /// <summary>Формат даты в параметрах: ISO 8601, UTC, до секунд.</summary>
        private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

        /// <summary>
        /// Основа и путь запроса одной строкой, без дополнительных параметров. На стыке основы и пути — ровно
        /// один слэш; остальной текст основы и пути не меняется. Путь, начинающийся с «?», и пустой путь
        /// присоединяются как есть.
        /// </summary>
        internal static string Compose(Query query, IEndpointSettings settings)
        {
            var url = query.Url;
            string basis;
            if (url.FullUrl != null)
                basis = url.FullUrl;
            else if (url.HostName != null)
                basis = FindHostAddress(settings, url.HostName, query.Id);
            else
                throw Fail(query.Id, "адрес не задан — нужна основа: имя хоста из настроек или полный URL.");

            if (!string.IsNullOrEmpty(url.Path) && url.Path[0] != '?' && basis.IndexOf('?') >= 0)
                throw Fail(query.Id, "путь к адресу с параметрами «?»: путь уехал бы в значение параметра. " +
                                     "Параметры — через SetParameter, основа — без «?».");
            var address = Join(basis, url.Path);
            if (address.IndexOf('#') >= 0)
                throw Fail(query.Id, "в адресе есть фрагмент «#».");
            return address;
        }

        /// <summary>
        /// Проверить адрес и собрать итог: схема только http или https, без логина и пароля; нормализованный
        /// вид для масок.
        /// </summary>
        /// <param name="address">Основа и путь (<see cref="Compose"/>).</param>
        /// <param name="url">Адрес для отправки — с параметрами.</param>
        /// <param name="queryId">Номер запроса для сообщения об ошибке.</param>
        internal static ResolvedUrl Resolve(string address, string url, int queryId)
        {
            if (!UrlController.TryParseInput(address, out var uri))
                throw Fail(queryId, $"адрес «{WithoutQuery(address)}» не является абсолютным адресом вида схема://хост.");

            var isHttp = uri.Scheme == Uri.UriSchemeHttp;
            if (!isHttp && uri.Scheme != Uri.UriSchemeHttps)
                throw Fail(queryId, $"схема «{uri.Scheme}» не поддерживается — только http и https.");
            if (uri.UserInfo.Length > 0)
                throw Fail(queryId, "в адресе заданы логин и пароль (user:pass@host).");

            var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port.ToString(CultureInfo.InvariantCulture);
            var maskInput = uri.Scheme + "://" + uri.Host.ToLowerInvariant() + port + uri.AbsolutePath;
            return new ResolvedUrl(url, maskInput, isHttp);
        }

        /// <summary>
        /// Добавить параметры к адресу. Значения форматируются в инвариантной культуре, имена и значения
        /// экранируются. Параметр, уже присутствующий в адресе, перезаписывается на своём месте,
        /// в лог пишется предупреждение.
        /// </summary>
        internal static string AppendParameters(string address, IEnumerable<KeyValuePair<string, object>> parameters,
            int queryId)
        {
            var queryStart = address.IndexOf('?');
            var head = queryStart < 0 ? address : address.Substring(0, queryStart);
            var names = new List<string>();
            var pieces = new List<string>();
            if (queryStart >= 0)
                foreach (var piece in address.Substring(queryStart + 1).Split('&'))
                {
                    if (piece.Length == 0)
                        continue;
                    var separator = piece.IndexOf('=');
                    names.Add(Uri.UnescapeDataString(separator < 0 ? piece : piece.Substring(0, separator)));
                    pieces.Add(piece);
                }

            foreach (var parameter in parameters)
            {
                var piece = Uri.EscapeDataString(parameter.Key) + "=" +
                            Uri.EscapeDataString(FormatValue(parameter.Value, parameter.Key, queryId));
                var index = names.IndexOf(parameter.Key);
                if (index < 0)
                {
                    names.Add(parameter.Key);
                    pieces.Add(piece);
                    continue;
                }

                Log.Print(LogLevel.Warning,
                    $"Запрос №{queryId}: параметр «{parameter.Key}» уже есть в адресе — значение перезаписано.",
                    nameof(UrlBuildController));
                pieces[index] = piece;
            }

            return pieces.Count == 0 ? head : head + "?" + string.Join("&", pieces);
        }

        /// <summary>
        /// Значение параметра строкой в инвариантной культуре: строка, целое, дробное, <c>bool</c>,
        /// дата (ISO 8601, UTC), enum (по имени). Другой тип — ошибка программиста.
        /// </summary>
        internal static string FormatValue(object value, string name, int queryId)
        {
            switch (value)
            {
                case string text:
                    return text;
                case bool flag:
                    return flag ? "true" : "false";
                case sbyte or byte or short or ushort or int or uint or long or ulong:
                    return ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
                case float number:
                    return number.ToString("R", CultureInfo.InvariantCulture);
                case double number:
                    return number.ToString("R", CultureInfo.InvariantCulture);
                case decimal number:
                    return number.ToString(CultureInfo.InvariantCulture);
                case DateTime date:
                    return date.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
                case DateTimeOffset date:
                    return date.UtcDateTime.ToString(DateFormat, CultureInfo.InvariantCulture);
                case Enum member:
                    return member.ToString();
                default:
                    throw Fail(queryId,
                        $"неподдерживаемый тип значения параметра «{name}»: {value?.GetType().Name ?? "null"}.");
            }
        }

        /// <summary>Соединить основу и путь: на стыке ровно один слэш.</summary>
        private static string Join(string basis, string path)
        {
            if (string.IsNullOrEmpty(path) || path[0] == '?')
                return basis + path;
            return basis.TrimEnd('/') + "/" + path.TrimStart('/');
        }

        /// <summary>
        /// Запрос адресован хосту, выключенному в активном окружении: основа — имя хоста (не полный URL), и имя
        /// в списке выключенных.
        /// </summary>
        internal static bool IsHostDisabled(Query query, IEndpointSettings settings)
        {
            var hostName = query.Url.FullUrl == null ? query.Url.HostName : null;
            if (hostName == null)
                return false;

            foreach (var environment in settings.Environments)
                if (string.Equals(environment.Key, settings.ActiveEnvironmentKey, StringComparison.Ordinal))
                    return environment.IsHostDisabled(hostName);
            return false;
        }

        /// <summary>Адрес хоста по имени в активном окружении.</summary>
        private static string FindHostAddress(IEndpointSettings settings, string hostName, int queryId)
        {
            foreach (var environment in settings.Environments)
            {
                if (!string.Equals(environment.Key, settings.ActiveEnvironmentKey, StringComparison.Ordinal))
                    continue;
                foreach (var host in environment.Hosts)
                    if (string.Equals(host.Key, hostName, StringComparison.Ordinal))
                        return host.Value;
                break;
            }

            throw Fail(queryId,
                $"неизвестное имя хоста «{hostName}» в окружении «{settings.ActiveEnvironmentKey}».");
        }

        /// <summary>Адрес без параметров — для сообщений: параметры могут быть секретными.</summary>
        private static string WithoutQuery(string address)
        {
            var queryStart = address.IndexOf('?');
            return queryStart < 0 ? address : address.Substring(0, queryStart);
        }

        private static Exception Fail(int queryId, string message) =>
            NetworkTools.Fail(new InvalidOperationException($"Запрос №{queryId}: {message}"),
                nameof(UrlBuildController));
    }
}
