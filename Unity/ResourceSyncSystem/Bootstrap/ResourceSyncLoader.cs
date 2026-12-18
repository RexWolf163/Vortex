#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Presets;
#if UNITY_EDITOR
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

            var keys = new string[settings.Providers.Count];
            for (var i = 0; i < keys.Length; i++)
                keys[i] = settings.Providers[i].Key;
            StringExtFile.RegisterLinkSource(nameof(ResourceSync), () => CollectValues(keys));
            ResourceSync.OnReady += CleanFiles;
        }

        // Источник ссылок ResourceSync: значения записей кэша провайдеров ассета
        private static List<string> CollectValues(IReadOnlyList<string> keys)
        {
            var values = new List<string>(keys.Count);
            foreach (var key in keys)
                if (ResourceSync.TryGet(key, out var value))
                    values.Add(value);
            return values;
        }

        // Отложенная чистка хранилища файлов: при готовности кэша на старте — до ответов провайдеров этого запуска —
        // удаляются файлы, на которые не ссылается ни один зарегистрированный источник ссылок. Сбой удаления не
        // мешает работе пакета; сбой источника обрабатывает хранилище.
        private static void CleanFiles()
        {
            try
            {
                StringExtFile.CleanFiles();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"{LogTag} чистка хранилища файлов не удалась: {exception.Message}");
            }
        }

        private static ResourceSyncSettings FindSettings()
        {
#if UNITY_EDITOR
            if (!ResourceSyncSettingsFinder.TryGetActive(out var settings, out var error))
                throw Fail(error, null);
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
