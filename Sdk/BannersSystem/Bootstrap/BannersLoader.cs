using System;
using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Presets;
#if UNITY_EDITOR
using UnityEditor;
using Vortex.Sdk.BannersSystem.Editor;
#endif

namespace Vortex.Sdk.BannersSystem.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета до загрузки первой сцены: найти единственный действующий пресет, передать шине его
    /// и контроллер основной логики, подписать признак готовности кэша ResourceSync.
    /// </summary>
    /// <remarks>
    /// Пресетов не ровно один — fast-fail: ошибка в лог и исключение. В редакторе пресет ищется тем же отбором
    /// пути, что попадёт в сборку (Resources, вне Editor-папок). Содержимое пресета здесь не проверяется.
    /// </remarks>
    internal static class BannersLoader
    {
        private const string LogTag = "[Banners]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            BannersBus.Bind(FindPreset());
            BannersBus.BindController(new BannerSetController());
            ResourceSync.OnReady += BannersBus.MarkCacheReady;
        }

        private static BannerSetPreset FindPreset()
        {
#if UNITY_EDITOR
            var paths = BannerSetPresetFinder.ActivePaths();
            var error = BannerSetPresetErrors.CountError(paths);
            if (error != null)
                throw Fail(error, null);
            var preset = AssetDatabase.LoadAssetAtPath<BannerSetPreset>(paths[0]);
            if (preset == null)
                throw Fail($"ассет «{paths[0]}» не загрузился.", null);
            return preset;
#else
            var found = Resources.LoadAll<BannerSetPreset>(string.Empty);
            var names = new string[found.Length];
            for (var i = 0; i < found.Length; i++)
                names[i] = found[i].name;
            var error = BannerSetPresetErrors.CountError(names);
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
