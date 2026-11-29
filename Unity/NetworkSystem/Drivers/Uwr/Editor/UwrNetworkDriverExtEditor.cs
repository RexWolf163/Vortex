#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Vortex.Core.NetworkSystem.Bus;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    public sealed partial class UwrNetworkDriver
    {
        private const string AssetFolder = "Assets/Resources/Settings";

        /// <summary>
        /// Регистрация в редакторе — отложенно, когда импорт и компиляция закончились: выборка ассетов
        /// посреди загрузки домена неполна. В Play и на входе в него регистрация переносится на возврат
        /// в режим редактирования — в игре регистрирует рантайм-точка.
        /// </summary>
        [InitializeOnLoadMethod]
        private static void EditorRegister() => Defer();

        private static void Defer() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.playModeStateChanged -= DeferUntilEditMode;
                EditorApplication.playModeStateChanged += DeferUntilEditMode;
                return;
            }

            if (EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                Defer();
                return;
            }

            if (!Network.SetDriver(Instance))
                Dispose();
        };

        private static void DeferUntilEditMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;
            EditorApplication.playModeStateChanged -= DeferUntilEditMode;
            Defer();
        }

        // Создать ассет, если внутри папок Resources его нет и файл с таким именем не занят. Только вне Play:
        // вызывается лишь у драйвера, принятого ядром, — у невыбранного ассет не появляется
        static partial void EnsureSettingsAsset()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(UwrNetworkSettings)))
                if (AssetDatabase.GUIDToAssetPath(guid).Contains("/Resources/"))
                    return;

            var path = $"{AssetFolder}/{nameof(UwrNetworkSettings)}.asset";
            if (File.Exists(path))
                return;

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "Settings");

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UwrNetworkSettings>(), path);
            Debug.Log($"[{LogTag}] Создан ассет настроек: {path}.");
        }
    }
}
#endif
