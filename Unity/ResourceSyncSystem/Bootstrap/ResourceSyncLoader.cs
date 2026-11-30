#if USING_VORTEX_RESOURCE_SYNC
using System;
using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Presets;
#if UNITY_EDITOR
using UnityEditor;
using Vortex.Unity.ResourceSyncSystem.Editor;
#endif

namespace Vortex.Unity.ResourceSyncSystem.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета до загрузки первой сцены: найти единственный действующий ассет настроек, проверить его
    /// общей проверкой пакета и передать провайдеры и предел ядру.
    /// </summary>
    /// <remarks>
    /// Ошибка ассета — fast-fail: ни один провайдер не стартует, готовность кэша не наступит. В редакторе ассет
    /// ищется тем же отбором пути, что попадёт в сборку (Resources, вне Editor-папок). Загрузчик приложения
    /// (<c>Loader</c>) не используется: самозапуск ничего не ждёт.
    /// </remarks>
    internal static class ResourceSyncLoader
    {
        private const string LogTag = "[ResourceSync]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            var settings = FindSettings();
            var errors = ResourceSyncSettingsController.CollectErrors(settings);
            if (errors.Count > 0)
                throw Fail($"ошибки настроек «{settings.name}»:\n{string.Join("\n", errors)}", settings);

            ResourceSyncBootstrap.Initialize(settings.Providers, settings.MaxEntryLength);
        }

        private static ResourceSyncSettings FindSettings()
        {
#if UNITY_EDITOR
            var paths = ResourceSyncSettingsFinder.ActivePaths();
            var error = ResourceSyncSettingsController.CountError(paths);
            if (error != null)
                throw Fail(error, null);
            var settings = AssetDatabase.LoadAssetAtPath<ResourceSyncSettings>(paths[0]);
            if (settings == null)
                throw Fail($"ассет «{paths[0]}» не загрузился.", null);
            return settings;
#else
            var found = Resources.LoadAll<ResourceSyncSettings>(string.Empty);
            var names = new string[found.Length];
            for (var i = 0; i < found.Length; i++)
                names[i] = found[i].name;
            var error = ResourceSyncSettingsController.CountError(names);
            if (error != null)
                throw Fail(error, null);
            return found[0];
#endif
        }

        private static Exception Fail(string message, UnityEngine.Object context)
        {
            var text = $"{LogTag} {message}";
            Debug.LogError(text, context);
            return new InvalidOperationException(text);
        }
    }
}
#endif
