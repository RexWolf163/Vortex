#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Vortex.Core.NetworkSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Abstractions;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Bus;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Controllers;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Model;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock
{
    /// <summary>
    /// Мок-драйвер сети: находит и проверяет свой ассет настроек, держит подкрутку и генератор случайных
    /// чисел, отдаёт ядру настройки и снимок возможностей, превращает подготовленную попытку в попытку мока
    /// по выбранному плану, публикует себя источником подкрутки для панели мока.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Выбор поведения и проверку настроек выполняют контроллеры; ход попытки — сама попытка. Регистрируется
    /// при старте приложения и в редакторе; ядро принимает драйвер, только если он выбран в DriverConfig.
    /// В редакторе вне Play отсутствующий ассет создаётся в <c>Assets/Resources/Settings</c>; в Play и в сборке
    /// его отсутствие — fast-fail.
    /// </para>
    /// <para>
    /// Инициализация: отключиться от слота панели → ассет → проверка → запись настроек и снимка возможностей →
    /// сброс подкрутки → подключиться к слоту → сигнал готовности. Упавшая повторная инициализация оставляет
    /// прежние настройки, а слот — пустым.
    /// </para>
    /// <para>
    /// Отладочный лог (переключатель <c>networkLogs</c>): номер запроса, номер попытки и источник поведения.
    /// Адрес, заголовки и тело драйвер в лог не пишет. Тип существует только в редакторе и отладочной сборке.
    /// </para>
    /// </remarks>
    internal sealed partial class MockNetworkDriver : Singleton<MockNetworkDriver>, INetworkDriver, IMockTweaksSource
    {
        private const string LogTag = nameof(MockNetworkDriver);

        private readonly MockTweaks _tweaks = new();
        private readonly System.Random _random = new();

        private MockNetworkSettings _settings;
        private Action<INetworkSettings> _settingsLink;
        private bool _canDownloadToFile;
        private bool _canStreamBodyFromFile;
        private bool _canForbidRedirects;
        private string[] _forbiddenHeaders = new string[0];

        /// <inheritdoc/>
        public event Action OnInit;

        /// <inheritdoc/>
        public bool CanDownloadToFile => _canDownloadToFile;

        /// <inheritdoc/>
        public bool CanStreamBodyFromFile => _canStreamBodyFromFile;

        /// <inheritdoc/>
        public bool HasUploadProgress => true;

        /// <inheritdoc/>
        public bool HasDownloadProgress => true;

        /// <inheritdoc/>
        public IReadOnlyCollection<string> ForbiddenHeaders => _forbiddenHeaders;

        /// <inheritdoc/>
        public bool CanForbidRedirects => _canForbidRedirects;

        /// <summary>Сеть «доступна», пока подкрутка не включила офлайн.</summary>
        public bool IsNetworkReachable => !_tweaks.IsOffline;

        /// <inheritdoc/>
        MockTweaks IMockTweaksSource.Tweaks => _tweaks;

        /// <inheritdoc/>
        IReadOnlyList<MockRule> IMockTweaksSource.Rules => _settings.Rules;

        /// <inheritdoc/>
        public void Init()
        {
            MockNetworkBus.Disconnect(this);
            EnsureSettingsAsset();
            var settings = LoadSettings();
            MockSettingsController.Validate(settings);

            _settings = settings;
            _canDownloadToFile = settings.CanDownloadToFile;
            _canStreamBodyFromFile = settings.CanStreamBodyFromFile;
            _canForbidRedirects = settings.CanForbidRedirects;
            _forbiddenHeaders = settings.ForbiddenHeaders.ToArray();
            _tweaks.ResetAll();

            MockNetworkBus.Connect(this);
            // Настройки — в ячейку контроллера, затем сигнал готовности: по нему контроллер их проверяет
            _settingsLink(settings);
            OnInit?.Invoke();
        }

        /// <summary>Отключиться от слота панели. Ядро сети драйвер не отключает: вызов не наступает.</summary>
        public void Destroy() => MockNetworkBus.Disconnect(this);

        /// <inheritdoc/>
        public void SetSettingsLink(Action<INetworkSettings> link) => _settingsLink = link;

        /// <inheritdoc/>
        public INetworkSettings GetSettings() => _settings;

        /// <inheritdoc/>
        /// <remarks>
        /// Ровно один ассет в папках Resources (без создания), настройки мока (правила и реакции), тот же ассет,
        /// с которым драйвер инициализирован; в редакторе — ещё ошибки InfoBox ассета (состав хостов и окружений).
        /// Снимок возможностей и запрещённых заголовков не сверяется с ассетом.
        /// </remarks>
        public IReadOnlyList<string> SelfCheckConfiguration()
        {
            try
            {
                var settings = LoadSettings();
                MockSettingsController.Validate(settings);
                if (!ReferenceEquals(settings, _settings))
                    throw Fail($"драйвер инициализирован не с ассетом «{settings.name}» — нужна переинициализация " +
                               "(перекомпиляция скриптов).");
#if UNITY_EDITOR
                var errors = settings.EnvironmentErrors();
                if (errors != null)
                    throw Fail($"ошибки ассета «{settings.name}»:\n{errors}");
                return settings.HostNames;
#else
                return Array.Empty<string>();
#endif
            }
            catch (InvalidOperationException)
            {
                // Ошибка уже в логе (Fail, LoadSettings, проверка мока): контракт самопроверки — null
                return null;
            }
        }

        /// <inheritdoc/>
        public INetworkAttempt CreateAttempt(PreparedAttempt attempt)
        {
            var plan = MockReactionController.Select(attempt, _settings, _tweaks, _random, out var isRuleMissing);
            if (isRuleMissing)
                Debug.LogWarning($"[{LogTag}] Запрос №{attempt.QueryId}, попытка №{attempt.AttemptNumber}: " +
                                 "нет правила для URL — ответ реакцией по умолчанию.");
            if (Settings.Data()?.NetworkDebugMode ?? false)
                Debug.Log($"[{LogTag}] Запрос №{attempt.QueryId}, попытка №{attempt.AttemptNumber}: {plan.Source}.");
            return new MockAttempt(attempt, plan);
        }

        // Ровно один ассет во всех папках Resources: ни одного или больше — fast-fail
        private static MockNetworkSettings LoadSettings()
        {
            var found = Resources.LoadAll<MockNetworkSettings>(string.Empty);
            if (found.Length == 1)
                return found[0];

            var text = found.Length == 0
                ? $"[{LogTag}] Ассет настроек мока ({nameof(MockNetworkSettings)}) не найден в папках Resources."
                : $"[{LogTag}] Ассетов настроек мока ({nameof(MockNetworkSettings)}) в папках Resources — " +
                  $"{found.Length}: {string.Join(", ", found.Select(asset => asset.name))}. Нужен ровно один.";
            Debug.LogError(text);
            throw new InvalidOperationException(text);
        }

        // Редактор вне Play: создать ассет, если его нет. В сборке вызов исчезает
        static partial void EnsureSettingsAsset();

        private static Exception Fail(string message)
        {
            var text = $"[{LogTag}] {message}";
            Debug.LogError(text);
            return new InvalidOperationException(text);
        }
    }
}
#endif
