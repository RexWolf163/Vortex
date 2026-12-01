using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Vortex.Core.AppSystem.Bus;
using Vortex.Core.NetworkSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.System.Abstractions;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    /// <summary>
    /// Сетевой драйвер на UnityWebRequest: находит свой ассет настроек и проверяет лимит редиректов, держит
    /// папку временных файлов запуска и строку <c>User-Agent</c>, объявляет возможности платформы, создаёт
    /// попытки, удаляет папку запуска при выходе из приложения.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Логики запросов не содержит: ход попытки — в самой попытке, таймауты и повторы — в ядре. Регистрируется
    /// при старте приложения и в редакторе; ядро принимает драйвер, только если он выбран в DriverConfig.
    /// В редакторе вне Play отсутствующий ассет создаётся в <c>Assets/Resources/Settings</c>; в Play и в сборке
    /// его отсутствие — fast-fail.
    /// </para>
    /// <para>
    /// Папка запуска заводится при первой инициализации и при повторной остаётся прежней; каталог на диске
    /// появляется с первым временным файлом. Чужие папки старше суток удаляются при инициализации в Play.
    /// На WebGL переходы, скачивание в файл и потоковое тело выполняет браузер: эти возможности — «нет».
    /// </para>
    /// </remarks>
    public sealed partial class UwrNetworkDriver : Singleton<UwrNetworkDriver>, INetworkDriver
    {
        private const string LogTag = nameof(UwrNetworkDriver);
        private const string FolderName = "VortexNetwork";

        private static readonly TimeSpan ForeignFolderMaxAge = TimeSpan.FromHours(24);

#if UNITY_WEBGL && !UNITY_EDITOR
        private static readonly bool IsBrowserTransport = true;
#else
        private static readonly bool IsBrowserTransport = false;
#endif

        private static readonly string[] PlayerForbiddenHeaders =
        {
            "Accept-Charset", "Accept-Encoding", "Access-Control-Request-Headers", "Access-Control-Request-Method",
            "Connection", "Content-Length", "Date", "Dnt", "Expect", "Host", "Keep-Alive", "Origin", "Referer", "Te",
            "Trailer", "Transfer-Encoding", "Upgrade", "Via", "X-Unity-Version"
        };

        private static readonly string[] BrowserForbiddenHeaders =
            PlayerForbiddenHeaders.Concat(new[] { "Cookie", "Cookie2", "User-Agent" }).ToArray();

        private UwrNetworkSettings _settings;
        private Action<INetworkSettings> _settingsLink;
        private UwrRunFolder _folder;
        private string _userAgent;

        /// <inheritdoc/>
        public event Action OnInit;

        /// <inheritdoc/>
        public bool CanDownloadToFile => !IsBrowserTransport;

        /// <inheritdoc/>
        public bool CanStreamBodyFromFile => !IsBrowserTransport;

        /// <inheritdoc/>
        public bool HasUploadProgress => true;

        /// <inheritdoc/>
        public bool HasDownloadProgress => true;

        /// <inheritdoc/>
        public IReadOnlyCollection<string> ForbiddenHeaders =>
            IsBrowserTransport ? BrowserForbiddenHeaders : PlayerForbiddenHeaders;

        /// <inheritdoc/>
        public bool CanForbidRedirects => !IsBrowserTransport;

        /// <inheritdoc/>
        public bool IsNetworkReachable => Application.internetReachability != NetworkReachability.NotReachable;

        /// <inheritdoc/>
        public void Init()
        {
            EnsureSettingsAsset();
            var settings = LoadSettings();
            if (settings.RedirectLimit < 0)
                throw Fail($"лимит редиректов {settings.RedirectLimit} в «{settings.name}» недопустим — нужно не меньше 0.");

            if (_folder == null)
            {
                _folder = new UwrRunFolder(Path.Combine(Application.temporaryCachePath, FolderName));
                App.OnExit += OnAppExit;
            }

            if (Application.isPlaying)
                _folder.DeleteForeign(ForeignFolderMaxAge);

            _settings = settings;
            _userAgent = IsBrowserTransport ? null : $"{Application.productName}/{Application.version}";

            try
            {
                // Настройки — в ячейку контроллера, затем сигнал готовности: по нему контроллер их проверяет
                _settingsLink(settings);
                OnInit?.Invoke();
            }
            finally
            {
                // Обработчик выхода — после обработчика ядра, который освобождает попытки
                App.OnExit -= OnAppExit;
                App.OnExit += OnAppExit;
            }
        }

        /// <summary>
        /// Ничего: папка принадлежит запуску и удаляется при выходе. Ядро сети драйвер не отключает — вызов
        /// не наступает.
        /// </summary>
        public void Destroy()
        {
        }

        /// <inheritdoc/>
        public void SetSettingsLink(Action<INetworkSettings> link) => _settingsLink = link;

        /// <inheritdoc/>
        public INetworkSettings GetSettings() => _settings;

        /// <inheritdoc/>
        /// <remarks>
        /// Ровно один ассет в папках Resources (без создания), лимит редиректов, тот же ассет, с которым драйвер
        /// инициализирован; в редакторе — ещё ошибки InfoBox ассета (состав хостов и окружений).
        /// </remarks>
        public IReadOnlyList<string> SelfCheckConfiguration()
        {
            try
            {
                var settings = LoadSettings();
                if (settings.RedirectLimit < 0)
                    throw Fail($"лимит редиректов {settings.RedirectLimit} в «{settings.name}» недопустим — нужно не меньше 0.");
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
                // Ошибка уже в логе (Fail, LoadSettings): контракт самопроверки — null
                return null;
            }
        }

        /// <inheritdoc/>
        public INetworkAttempt CreateAttempt(PreparedAttempt attempt) =>
            new UwrAttempt(attempt, _folder, IsBrowserTransport ? (int?)null : _settings.RedirectLimit, _userAgent);

        private void OnAppExit() => _folder.Delete();

        // Ровно один ассет во всех папках Resources: ни одного или больше — fast-fail
        private static UwrNetworkSettings LoadSettings()
        {
            var found = Resources.LoadAll<UwrNetworkSettings>(string.Empty);
            if (found.Length == 1)
                return found[0];
            throw Fail(found.Length == 0
                ? $"ассет настроек ({nameof(UwrNetworkSettings)}) не найден в папках Resources."
                : $"ассетов настроек ({nameof(UwrNetworkSettings)}) в папках Resources — {found.Length}: " +
                  $"{string.Join(", ", found.Select(asset => asset.name))}. Нужен ровно один.");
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
