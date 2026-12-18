#if UNITY_EDITOR && USING_VORTEX_RESOURCE_SYNC
using UnityEditor;
using UnityEngine;
using Vortex.Unity.Extensions.Editor;
using Vortex.Unity.ResourceSyncSystem.Presets;

namespace Vortex.Unity.ResourceSyncSystem.Editor
{
    /// <summary>
    /// Меню-команда быстрого доступа: <c>Tools/Vortex/Configs/ResourceSync Settings</c> — подсветить действующий
    /// ассет <see cref="ResourceSyncSettings"/> в Project.
    /// </summary>
    public static class MenuController
    {
        /// <summary>Подсветить действующий ассет настроек. Ассета нет или их больше одного — ошибка в лог.</summary>
        [MenuItem("Tools/Vortex/Configs/ResourceSync Settings")]
        private static void FindResourceSyncSettings()
        {
            if (!ResourceSyncSettingsFinder.TryGetActive(out var settings, out var error))
            {
                Debug.LogError($"[ResourceSync] {error}");
                return;
            }

            MenuConfigSearchController.FindAsset(settings);
        }
    }
}
#endif
