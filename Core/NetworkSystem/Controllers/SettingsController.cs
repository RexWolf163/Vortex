using System;
using System.Collections.Generic;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Проверка настроек связи при подключении драйвера: окружения и адреса хостов, маски и провайдеры правил,
    /// таймаут и лимиты. Каждая ошибка — fast-fail с сообщением.
    /// </summary>
    internal static class SettingsController
    {
        /// <summary>Проверить настройки связи. Первая найденная ошибка — исключение.</summary>
        /// <param name="settings">Настройки связи от драйвера.</param>
        /// <param name="forbiddenHeaders">Заголовки, которые транспорт не даёт установить.</param>
        internal static void Validate(INetworkSettings settings, IReadOnlyCollection<string> forbiddenHeaders)
        {
            ValidateEnvironments(settings);
            ValidateRules(settings);
            ValidateLimits(settings);
            ValidateDefaults(settings, forbiddenHeaders);
        }

        /// <summary>
        /// Политика повторов и заголовки по умолчанию. Значения политики проверяет она сама при создании:
        /// здесь она читается, чтобы ошибка проявилась при старте, а не на первом запросе.
        /// </summary>
        private static void ValidateDefaults(IRequestDefaults settings, IReadOnlyCollection<string> forbiddenHeaders)
        {
            if (settings.DefaultRetryPolicy == null)
                throw Fail("политика повторов по умолчанию не задана.");

            foreach (var header in settings.DefaultHeaders)
            {
                if (string.IsNullOrEmpty(header.Key))
                    throw Fail("заголовок по умолчанию с пустым именем.");
                if (HeaderController.HasControl(header.Key) || HeaderController.HasControl(header.Value))
                    throw Fail($"заголовок по умолчанию «{header.Key}»: управляющий символ в имени или значении.");
                foreach (var name in forbiddenHeaders)
                    if (string.Equals(name, header.Key, StringComparison.OrdinalIgnoreCase))
                        throw Fail($"заголовок по умолчанию «{header.Key}» транспорт установить не даёт.");
            }
        }

        private static void ValidateEnvironments(IEndpointSettings settings)
        {
            if (string.IsNullOrEmpty(settings.ActiveEnvironmentKey))
                throw Fail("ключ активного окружения пуст.");

            var keys = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> referenceNames = null;
            foreach (var environment in settings.Environments)
            {
                if (string.IsNullOrEmpty(environment.Key))
                    throw Fail("ключ окружения пуст.");
                if (!keys.Add(environment.Key))
                    throw Fail($"ключ окружения «{environment.Key}» повторяется.");

                var names = ValidateHosts(environment);
                referenceNames ??= names;
                if (!names.SetEquals(referenceNames))
                    throw Fail($"набор имён хостов окружения «{environment.Key}» отличается от остальных окружений.");
            }

            if (!keys.Contains(settings.ActiveEnvironmentKey))
                throw Fail($"активное окружение «{settings.ActiveEnvironmentKey}» не найдено среди окружений.");
        }

        /// <summary>Проверить хосты окружения и вернуть набор их имён.</summary>
        private static HashSet<string> ValidateHosts(NetworkEnvironment environment)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var host in environment.Hosts)
            {
                if (!names.Add(host.Key))
                    throw Fail($"имя хоста «{host.Key}» повторяется в окружении «{environment.Key}».");
                // Выключенный хост не используется: его адрес не проверяется (может быть пустым)
                if (!environment.IsHostDisabled(host.Key) && !IsValidHostAddress(host.Value))
                    throw Fail($"адрес хоста «{host.Key}» в окружении «{environment.Key}» невалиден: нужен " +
                               "абсолютный адрес http или https без логина и пароля, без параметров «?» " +
                               "и фрагмента «#».");
            }

            foreach (var disabled in environment.DisabledHosts)
                if (!names.Contains(disabled))
                    throw Fail($"выключенный хост «{disabled}» не найден среди хостов окружения «{environment.Key}».");

            return names;
        }

        /// <summary>
        /// Адрес хоста — основа запроса: к нему присоединяется путь, поэтому параметры и фрагмент в нём
        /// недопустимы (путь уехал бы в значение параметра). Параметры — через <c>SetParameter</c>.
        /// </summary>
        private static bool IsValidHostAddress(string address) =>
            !string.IsNullOrEmpty(address)
            && address.IndexOf('?') < 0 && address.IndexOf('#') < 0
            && UrlController.TryParseInput(address, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.UserInfo.Length == 0;

        private static void ValidateRules(INetworkSettings settings)
        {
            if (settings.DefaultBodyProvider == null)
                throw Fail("провайдер тела по умолчанию не задан.");

            var index = 0;
            foreach (var rule in settings.BodyProviderRules)
            {
                ValidateMask(rule.Mask, $"правило провайдера тела №{index}");
                if (rule.Provider == null)
                    throw Fail($"правило провайдера тела №{index}: провайдер не задан.");
                index++;
            }

            index = 0;
            foreach (var rule in settings.AuthRules)
            {
                ValidateMask(rule.Mask, $"правило авторизации №{index}");
                if (rule.Provider == null)
                    throw Fail($"правило авторизации №{index}: провайдер не задан.");
                if (string.IsNullOrEmpty(rule.Provider.TokenSourceKey))
                    throw Fail($"правило авторизации №{index}: ключ источника токена у провайдера пуст.");
                index++;
            }
        }

        private static void ValidateMask(Mask mask, string place)
        {
            if (mask == null)
                throw Fail($"{place}: маска не задана.");
            var validation = mask.Validate();
            if (!validation.IsValid)
                throw Fail($"{place}: маска невалидна — {validation.Message}");
        }

        private static void ValidateLimits(INetworkSettings settings)
        {
            var timeout = settings.DefaultTimeout;
            if (!(timeout > 0f) || float.IsInfinity(timeout))
                throw Fail("таймаут попытки по умолчанию — конечное число больше 0.");
            if (settings.MaxConcurrent < 1)
                throw Fail("лимит одновременно выполняющихся запросов — не меньше 1.");
            if (settings.MaxRequestBodySize <= 0)
                throw Fail("лимит размера тела запроса — больше 0.");
            if (settings.MaxResponseSize <= 0)
                throw Fail("лимит размера ответа — больше 0.");
            if (settings.LogBodyLength < 0)
                throw Fail("длина тела в логе — не меньше 0.");
        }

        private static Exception Fail(string message) =>
            NetworkTools.Fail(new InvalidOperationException("Настройки связи: " + message),
                nameof(SettingsController));
    }
}
