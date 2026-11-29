using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Выбор по маскам адреса — сверху вниз до первого совпадения: провайдер тела, правило авторизации,
    /// разрешён ли http-хост.
    /// </summary>
    internal static class RuleController
    {
        /// <summary>Провайдер тела для адреса: первое совпавшее правило, иначе провайдер по умолчанию.</summary>
        internal static BodyProvider FindBodyProvider(IRequestDefaults settings, string maskInput)
        {
            foreach (var rule in settings.BodyProviderRules)
                if (rule.Mask.IsMatch(maskInput))
                    return rule.Provider;
            return settings.DefaultBodyProvider;
        }

        /// <summary>Правило авторизации для адреса: первое совпавшее. <c>null</c> — запрос без авторизации.</summary>
        internal static AuthRule FindAuthRule(ISecuritySettings settings, string maskInput)
        {
            foreach (var rule in settings.AuthRules)
                if (rule.Mask.IsMatch(maskInput))
                    return rule;
            return null;
        }

        /// <summary>Входит ли http-адрес в список разрешённых http-хостов.</summary>
        internal static bool IsHttpAllowed(ISecuritySettings settings, string maskInput)
        {
            foreach (var mask in settings.AllowedHttpHosts)
                if (mask.IsMatch(maskInput))
                    return true;
            return false;
        }
    }
}
