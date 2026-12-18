using System;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Presets;
#if UNITY_EDITOR
using Vortex.Sdk.BannersSystem.Editor;
#endif

namespace Vortex.Sdk.BannersSystem.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета до загрузки первой сцены: зарегистрировать источник ссылок на файлы баннеров, найти
    /// единственный действующий пресет, передать шине его и контроллеры, при готовности кэша ResourceSync —
    /// запустить синхронизацию манифеста и подписать её на итоги провайдеров.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Источник ссылок «Banners» регистрируется первым и безусловно: иначе при ошибке пресета или выключенной
    /// синхронизации чистка хранилища удалила бы файлы подтверждённого манифеста.</item>
    /// <item>Пресетов не ровно один — fast-fail: ошибка в лог и исключение. В редакторе пресет ищется тем же отбором
    /// пути, что попадёт в сборку (Resources, вне Editor-папок). Содержимое пресета здесь не проверяется: что
    /// синхронизации нет, решает оркестратор.</item>
    /// <item>На итоги ResourceSync подписка ставится в обработчике готовности кэша (контракт ResourceSync), ровно
    /// одна, и только если синхронизация запущена. Сбой запуска обрабатывает оркестратор (ошибка в лог и завершение
    /// ожидания): самозапуск только связывает.</item>
    /// </list>
    /// </remarks>
    internal static class BannersLoader
    {
        private const string LogTag = "[Banners]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            StringExtFile.RegisterLinkSource("Banners", () => BannersSyncDataController.Data.CollectLinks());
            BannersBus.Bind(FindPreset());
            BannersBus.BindController(new BannerSetController());
            BannersBus.BindSyncController(new BannerSyncController());
            ResourceSync.OnReady += OnCacheReady;
        }

        // Готовность кэша ResourceSync: запуск синхронизации. Подписка на итоги — только если синхронизация запущена
        private static void OnCacheReady()
        {
            ResourceSync.OnResult -= BannersBus.HandleResourceResult;
            if (BannersBus.StartSync())
                ResourceSync.OnResult += BannersBus.HandleResourceResult;
        }

        private static BannerSetPreset FindPreset()
        {
#if UNITY_EDITOR
            if (!BannerSetPresetFinder.TryGetActive(out var preset, out var error))
                throw Fail(error, null);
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
