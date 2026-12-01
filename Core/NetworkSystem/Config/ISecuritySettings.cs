using System.Collections.Generic;

namespace Vortex.Core.NetworkSystem.Config
{
    /// <summary>
    /// Защита: правила авторизации, следование редиректам с авторизацией, имена заголовков и параметров,
    /// скрываемых в логах, длина тела в логе. Разрешён ли http вообще, решает платформа (настройка Unity
    /// «Allow downloads over HTTP», политики Android и iOS); токен по http не уходит в любом случае.
    /// </summary>
    public interface ISecuritySettings
    {
        /// <summary>Правила авторизации, в порядке проверки. Адрес без совпадения идёт без авторизации.</summary>
        IReadOnlyList<AuthRule> AuthRules { get; }

        /// <summary>
        /// Следовать ли редиректам в запросах с авторизацией. <c>false</c> — переход не выполняется,
        /// токен на новый адрес не уходит.
        /// </summary>
        bool FollowAuthRedirects { get; }

        /// <summary>Имена заголовков и параметров, значения которых скрываются в логах.</summary>
        IReadOnlyList<string> MaskedNames { get; }

        /// <summary>Наибольшая длина тела запроса и ответа в логе, символы.</summary>
        int LogBodyLength { get; }
    }
}
