using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.NetworkSystem.Providers;
using Vortex.Unity.NetworkSystem.Providers;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Общие настройки связи в виде полей ассета и их выдача в виде данных ядра
    /// (<see cref="INetworkSettings"/>). Ассеты драйверов наследуют его и добавляют параметры своего транспорта.
    /// </summary>
    /// <remarks>
    /// Ассет значения не проверяет и ничего не выбирает: проверку настроек, выбор окружения и поиск по маскам
    /// выполняет контроллер. Объекты ядра собираются из полей при первом обращении и запоминаются; запомненное
    /// сбрасывается при загрузке ассета и при его правке в инспекторе. В рантайме ассет не меняется.
    /// Неверные значения политики повторов и её условий дают исключение ядра (fast-fail) при чтении
    /// <see cref="DefaultRetryPolicy"/>: их проверяют конструктор политики и фабрики условий.
    /// </remarks>
    public abstract class NetworkSettingsAsset : ScriptableObject, INetworkSettings
    {
        private const string EndpointGroup = "Куда обращаться";
        private const string DefaultsGroup = "Значения запроса по умолчанию";
        private const string LimitsGroup = "Ограничения нагрузки";
        private const string SecurityGroup = "Защита";

        #region Куда обращаться

        [BoxGroup(EndpointGroup)]
        [SerializeField, Tooltip("Окружения: у каждого свой ключ и адреса хостов. " +
                                 "Набор имён хостов у всех окружений одинаковый.")]
        private EnvironmentEntry[] environments = new EnvironmentEntry[0];

        [BoxGroup(EndpointGroup)]
        [SerializeField, ValueDropdown("$EnvironmentKeys")]
        [Tooltip("Ключ окружения, адреса которого используются.")]
        private string activeEnvironmentKey;

        #endregion

        #region Значения запроса по умолчанию

        [BoxGroup(DefaultsGroup)]
        [SerializeField, Tooltip("Таймаут одной попытки, секунды. Действует, если запрос не задал свой.")]
        private float defaultTimeout = 30f;

        [BoxGroup(DefaultsGroup)]
        [SerializeField, Tooltip("Политика повторов для запросов, не задавших свою.")]
        private RetryPolicyEntry defaultRetryPolicy = new();

        [BoxGroup(DefaultsGroup)]
        [SerializeField, Tooltip("Заголовки, добавляемые к каждому запросу.")]
        private HeaderEntry[] defaultHeaders = new HeaderEntry[0];

        [BoxGroup(DefaultsGroup)]
        [SerializeField, Tooltip("HTTP-метод простых запросов.")]
        private QueryMethod simpleMethod = QueryMethod.Post;

        [BoxGroup(DefaultsGroup)]
        [SerializeReference, Tooltip("Провайдер тела для адресов, не совпавших ни с одним правилом.")]
        private BodyProvider defaultBodyProvider = new JsonUtilityBodyProvider();

        [BoxGroup(DefaultsGroup)]
        [SerializeField, Tooltip("Исключения «маска адреса → провайдер тела». " +
                                 "Проверяются сверху вниз до первого совпадения.")]
        private BodyProviderRuleEntry[] bodyProviderRules = new BodyProviderRuleEntry[0];

        #endregion

        #region Ограничения нагрузки

        [BoxGroup(LimitsGroup)]
        [SerializeField, Tooltip("Сколько запросов выполняется одновременно. Остальные ждут в очереди.")]
        private int maxConcurrent = 4;

        [BoxGroup(LimitsGroup)]
        [SerializeField, Tooltip("Наибольший размер тела запроса, байты.")]
        private long maxRequestBodySize = 10L * 1024 * 1024;

        [BoxGroup(LimitsGroup)]
        [SerializeField, Tooltip("Наибольший размер ответа, байты.")]
        private long maxResponseSize = 20L * 1024 * 1024;

        #endregion

        #region Защита

        [BoxGroup(SecurityGroup)]
        [SerializeReference, Tooltip("Адреса, к которым разрешён доступ по http. Остальные http-адреса — ошибка.")]
        private Mask[] allowedHttpHosts = new Mask[0];

        [BoxGroup(SecurityGroup)]
        [SerializeField, Tooltip("Правила авторизации «маска адреса → провайдер авторизации». Сверху вниз " +
                                 "до первого совпадения; нет совпадения — запрос без авторизации.")]
        private AuthRuleEntry[] authRules = new AuthRuleEntry[0];

        [BoxGroup(SecurityGroup)]
        [InfoBox("При переходе транспорт может переслать заголовок авторизации на новый адрес, в том числе " +
                 "на чужой хост или по http. Включать, только если все серверы под правилами авторизации свои " +
                 "и перенаправляют в пределах доверенных https-хостов.",
            InfoMessageType.Warning)]
        [SerializeField, Tooltip("Следовать ли переходам (редиректам) для запросов с авторизацией.")]
        private bool followAuthRedirects;

        [BoxGroup(SecurityGroup)]
        [SerializeField, Tooltip("Имена заголовков и параметров, значения которых в логах скрываются.")]
        private string[] maskedNames = { "Authorization" };

        [BoxGroup(SecurityGroup)]
        [SerializeField, Tooltip("До скольких символов обрезаются тела запроса и ответа в логе.")]
        private int logBodyLength = 1024;

        #endregion

        #region Запомненные объекты ядра

        [NonSerialized] private NetworkEnvironment[] _environments;
        [NonSerialized] private RetryPolicy _defaultRetryPolicy;
        [NonSerialized] private KeyValuePair<string, string>[] _defaultHeaders;
        [NonSerialized] private BodyProviderRule[] _bodyProviderRules;
        [NonSerialized] private AuthRule[] _authRules;

        #endregion

        #region IEndpointSettings

        /// <inheritdoc/>
        public IReadOnlyList<NetworkEnvironment> Environments =>
            _environments ??= environments.Select(entry => entry.ToEnvironment()).ToArray();

        /// <inheritdoc/>
        public string ActiveEnvironmentKey => activeEnvironmentKey;

        #endregion

        #region IRequestDefaults

        /// <inheritdoc/>
        public float DefaultTimeout => defaultTimeout;

        /// <inheritdoc/>
        public RetryPolicy DefaultRetryPolicy => _defaultRetryPolicy ??= defaultRetryPolicy.ToPolicy();

        /// <inheritdoc/>
        public IReadOnlyList<KeyValuePair<string, string>> DefaultHeaders =>
            _defaultHeaders ??= defaultHeaders
                .Select(header => new KeyValuePair<string, string>(header.Name, header.Value)).ToArray();

        /// <inheritdoc/>
        public QueryMethod SimpleMethod => simpleMethod;

        /// <inheritdoc/>
        public BodyProvider DefaultBodyProvider => defaultBodyProvider;

        /// <inheritdoc/>
        public IReadOnlyList<BodyProviderRule> BodyProviderRules =>
            _bodyProviderRules ??= bodyProviderRules.Select(entry => entry.ToRule()).ToArray();

        #endregion

        #region ILimitSettings

        /// <inheritdoc/>
        public int MaxConcurrent => maxConcurrent;

        /// <inheritdoc/>
        public long MaxRequestBodySize => maxRequestBodySize;

        /// <inheritdoc/>
        public long MaxResponseSize => maxResponseSize;

        #endregion

        #region ISecuritySettings

        /// <inheritdoc/>
        public IReadOnlyList<Mask> AllowedHttpHosts => allowedHttpHosts;

        /// <inheritdoc/>
        public IReadOnlyList<AuthRule> AuthRules => _authRules ??= authRules.Select(entry => entry.ToRule()).ToArray();

        /// <inheritdoc/>
        public bool FollowAuthRedirects => followAuthRedirects;

        /// <inheritdoc/>
        public IReadOnlyList<string> MaskedNames => maskedNames;

        /// <inheritdoc/>
        public int LogBodyLength => logBodyLength;

        #endregion

        /// <summary>
        /// Ассет загружен: сбросить запомненные объекты ядра. Наследник, переопределяя метод, обязан вызвать
        /// базовый: иначе сброс не сработает.
        /// </summary>
        protected virtual void OnEnable() => ResetCache();

        /// <summary>
        /// Ассет изменён в инспекторе: сбросить запомненные объекты ядра. Наследник, переопределяя метод,
        /// обязан вызвать базовый: иначе сброс не сработает.
        /// </summary>
        protected virtual void OnValidate() => ResetCache();

        private void ResetCache()
        {
            _environments = null;
            _defaultRetryPolicy = null;
            _defaultHeaders = null;
            _bodyProviderRules = null;
            _authRules = null;
        }

#if UNITY_EDITOR
        // Источник выпадающего списка активного окружения: ключи окружений этого ассета, пустые пропускаются.
        // Существует только в редакторе: в билде инспектора нет.
        private IEnumerable<string> EnvironmentKeys()
        {
            foreach (var environment in environments)
                if (!string.IsNullOrEmpty(environment.Key))
                    yield return environment.Key;
        }
#endif
    }
}
