#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Presets;
using Vortex.Unity.Extensions.Editor;

namespace Vortex.Sdk.BannersSystem.Editor
{
    /// <summary>
    /// Меню-команда быстрого доступа: <c>Tools/Vortex/Configs/Banners Settings</c> — подсветить действующий
    /// ассет <see cref="BannerSetPreset"/> в Project.
    /// </summary>
    internal static class MenuController
    {
        /// <summary>Подсветить действующий пресет. Пресета нет или их больше одного — ошибка в лог.</summary>
        [MenuItem("Tools/Vortex/Configs/Banners Settings")]
        private static void FindBannerSetPreset()
        {
            var paths = BannerSetPresetFinder.ActivePaths();
            var error = BannerSetPresetErrors.CountError(paths);
            if (error != null)
            {
                Debug.LogError($"[Banners] {error}");
                return;
            }

            MenuConfigSearchController.FindAsset(AssetDatabase.LoadAssetAtPath<BannerSetPreset>(paths[0]));
        }
    }
}
#endif
