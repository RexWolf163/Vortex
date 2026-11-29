#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Vortex.Core.NetworkSystem.Bus;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock
{
    internal sealed partial class MockNetworkDriver
    {
        private const string AssetFolder = "Assets/Resources/Settings";

        // Минимальное окружение нового ассета: мок в сеть не ходит, адрес нужен только проверке настроек ядра
        private const string MinimalEnvironmentKey = "mock";
        private const string MinimalHostName = "api";
        private const string MinimalHostAddress = "https://mock.local";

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

            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(MockNetworkSettings)))
                if (AssetDatabase.GUIDToAssetPath(guid).Contains("/Resources/"))
                    return;

            var path = $"{AssetFolder}/{nameof(MockNetworkSettings)}.asset";
            if (File.Exists(path))
                return;

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "Settings");

            var asset = ScriptableObject.CreateInstance<MockNetworkSettings>();
            FillMinimalEnvironment(asset);
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[{LogTag}] Создан ассет настроек мока: {path}. Общий список хостов: «{MinimalHostName}»; " +
                      $"окружение «{MinimalEnvironmentKey}»: «{MinimalHostName}» → {MinimalHostAddress}.");
        }

        // Поля общих настроек связи закрыты в базовом ассете: заполняются через сериализацию, как в инспекторе
        private static void FillMinimalEnvironment(MockNetworkSettings asset)
        {
            var serialized = new SerializedObject(asset);
            var hostNames = serialized.FindProperty("hostNames");
            hostNames.arraySize = 1;
            hostNames.GetArrayElementAtIndex(0).stringValue = MinimalHostName;
            var environments = serialized.FindProperty("environments");
            environments.arraySize = 1;
            var environment = environments.GetArrayElementAtIndex(0);
            environment.FindPropertyRelative("key").stringValue = MinimalEnvironmentKey;
            var hosts = environment.FindPropertyRelative("hosts");
            hosts.arraySize = 1;
            var host = hosts.GetArrayElementAtIndex(0);
            host.FindPropertyRelative("name").stringValue = MinimalHostName;
            host.FindPropertyRelative("address").stringValue = MinimalHostAddress;
            serialized.FindProperty("activeEnvironmentKey").stringValue = MinimalEnvironmentKey;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
