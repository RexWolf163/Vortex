using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Unity.UI.TweenerSystem;
using Vortex.Unity.UI.TweenerSystem.TweenLogics;
using Vortex.Unity.UIProviderSystem.Presets;
using Vortex.Unity.UIProviderSystem.View;
#if USING_VORTEX_CURSOR
using Vortex.Unity.UI.VirtualCursorSystem.Focus;
#endif
#if ENABLE_ADDRESSABLES
using System.Collections.Generic;
using Vortex.Unity.AssetCacheSystem.Handler;
using Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor;
#endif

namespace Vortex.Unity.UI.UIBuilder
{
    /// <summary>Параметры создания интерфейса (<see cref="UserInterfaceBuilder.Create"/>).</summary>
    internal sealed class UserInterfaceDraft
    {
        /// <summary>Имя корня интерфейса и, если создаётся, ассета пресета.</summary>
        public string Name;

        /// <summary>Твин подложки-крышки.</summary>
        public TweenPreset CoverTween;

        /// <summary>Цвет подложки-крышки.</summary>
        public Color CoverColor;

        /// <summary>Твин основного контейнера.</summary>
        public TweenPreset ContainerTween;

        /// <summary>Префаб содержимого, который контейнер подгружает при открытии; null — ссылка остаётся пустой.</summary>
        public GameObject ContentPrefab;

        /// <summary>Папка нового ассета пресета интерфейса; null — пресет не создаётся.</summary>
        public string PresetFolder;
    }

    /// <summary>
    /// Сборка интерфейса по образцу <c>Hub.prefab</c>:
    /// <code>
    /// &lt;имя&gt;            UserInterface (пресет, tweeners → [StartTweener])
    /// ├── [StartTweener]  TweenerHub: CanvasOpacityLogic подложки и контейнера
    /// ├── Background      Image (цвет подложки) + CanvasGroup
    /// └── Container       CanvasGroup + FocusGroup + DataStorageTransport (префаб содержимого)
    /// </code>
    /// Подложка открывается сразу, а закрывается через секунду после начала закрытия; контейнер — без задержек.
    /// Слой, чей твин выключает объект в начальной точке, создаётся выключенным: его включит твинер.
    /// </summary>
    internal static class UserInterfaceBuilder
    {
        private const string LogPrefix = "[UIBuilder]";
        private const string TweenerName = "[StartTweener]";
        private const string CoverName = "Background";
        private const string ContainerName = "Container";

        /// <summary>Задержка закрытия подложки, сек: крышка уходит после того, как начал гаснуть контейнер.</summary>
        private const float CoverBackDelay = 1f;

        // Поля, закрытые в своих классах: пишутся через SerializedObject
        private const string HubTweenersField = "tweeners";
        private const string OffsetField = "offset";
        private const string OffsetBackField = "offsetBack";
        private const string PresetField = "preset";
        private const string RaycastOnStartField = "raycastOnStart";
        private const string RaycastOnEndField = "raycastOnEnd";
        private const string CanvasGroupField = "canvasGroup";
        private const string InterfacePresetField = "preset";
        private const string InterfaceTweenersField = "tweeners";
        private const string RecordNameField = "nameRecord";
        private const string RecordGuidField = "guid";
#if ENABLE_ADDRESSABLES
        private const string PrefabReferenceGuidField = "prefabReference.m_AssetGUID";
#endif

        /// <summary>
        /// Путь ассета пресета для <paramref name="name"/> в <paramref name="folder"/>.
        /// </summary>
        public static string GetPresetPath(string folder, string name) => $"{folder}/{name}.asset";

        /// <summary>
        /// Собрать интерфейс под <paramref name="parent"/>. Одна запись Undo на всю иерархию; при ошибке созданное
        /// убирается вместе с ассетом пресета. Пресет помечается для базы данных, если активен Addressables-драйвер:
        /// не вышло — предупреждение, интерфейс и ассет остаются.
        /// </summary>
        public static void Create(GameObject parent, UserInterfaceDraft draft)
        {
            if (parent.GetComponent<RectTransform>() == null)
                Debug.LogWarning($"{LogPrefix} Родитель «{parent.name}» не UI-объект (нет RectTransform).", parent);

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Create UserInterface");

            GameObject root = null;
            string presetPath = null;
            try
            {
                root = CreateStretched(draft.Name, parent);
                var hub = CreateTweener(root);
                var cover = CreateCover(root, draft);
                var container = CreateContainer(root, draft);
                FillTweener(hub, draft, cover, container);

                var presetGuid = string.Empty;
                if (draft.PresetFolder != null)
                {
                    presetPath = GetPresetPath(draft.PresetFolder, draft.Name);
                    presetGuid = CreatePreset(presetPath, draft.Name);
                }

                FillInterface(root.AddComponent<UserInterface>(), presetGuid, hub);

                // Слои включаются последними: до этого ни один компонент не должен ожить без ссылок
                cover.gameObject.SetActive(!draft.CoverTween.offOnStartPoint);
                container.gameObject.SetActive(!draft.ContainerTween.offOnStartPoint);

                // Регистрация после сборки: отмена удаляет интерфейс целиком
                Undo.RegisterCreatedObjectUndo(root, "Create UserInterface");
                EditorSceneManager.MarkSceneDirty(root.scene);
                Selection.activeGameObject = root;
                Undo.CollapseUndoOperations(group);
            }
            catch (Exception e)
            {
                if (root != null)
                    UnityEngine.Object.DestroyImmediate(root);
                if (presetPath != null && AssetDatabase.LoadMainAssetAtPath(presetPath) != null)
                    AssetDatabase.DeleteAsset(presetPath);
                Debug.LogException(e);
                return;
            }

            if (presetPath != null)
                MarkAsDatabasePreset(presetPath);
        }

        private static GameObject CreateStretched(string name, GameObject parent)
        {
            var layer = new GameObject(name, typeof(RectTransform));
            // Родитель и слой (Layer) — как у штатного «Create Empty Child»
            GameObjectUtility.SetParentAndAlign(layer, parent);

            var rect = (RectTransform)layer.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return layer;
        }

        // Служебный узел на обычном Transform: твинер не управляет своим RectTransform
        private static TweenerHub CreateTweener(GameObject root)
        {
            var node = new GameObject(TweenerName);
            GameObjectUtility.SetParentAndAlign(node, root);
            return node.AddComponent<TweenerHub>();
        }

        private static CanvasGroup CreateCover(GameObject root, UserInterfaceDraft draft)
        {
            var layer = CreateStretched(CoverName, root);
            layer.SetActive(false);

            var image = layer.AddComponent<Image>();
            image.color = draft.CoverColor;
            // Крышка не участвует в маскировании и перекрывает ввод под интерфейсом
            image.maskable = false;
            image.raycastTarget = true;

            var group = layer.AddComponent<CanvasGroup>();
            group.alpha = draft.CoverTween.curve.Evaluate(0f);
            group.blocksRaycasts = true;
            return group;
        }

        private static CanvasGroup CreateContainer(GameObject root, UserInterfaceDraft draft)
        {
            var layer = CreateStretched(ContainerName, root);
            layer.SetActive(false);

            var group = layer.AddComponent<CanvasGroup>();
            group.alpha = draft.ContainerTween.curve.Evaluate(0f);
            // Ввод — только когда контейнер проявился целиком
            group.blocksRaycasts = false;

#if USING_VORTEX_CURSOR
            layer.AddComponent<FocusGroup>();
#else
            Debug.LogWarning($"{LogPrefix} Нет USING_VORTEX_CURSOR: FocusGroup на контейнер не добавлен.", layer);
#endif

#if ENABLE_ADDRESSABLES
            var transport = layer.AddComponent<DataStorageTransport>();
            if (draft.ContentPrefab != null)
            {
                var serialized = new SerializedObject(transport);
                Require(serialized, PrefabReferenceGuidField).stringValue =
                    AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(draft.ContentPrefab));
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
#else
            Debug.LogWarning($"{LogPrefix} Нет ENABLE_ADDRESSABLES: загрузчик содержимого на контейнер не добавлен.",
                layer);
#endif
            return group;
        }

        private static void FillTweener(TweenerHub hub, UserInterfaceDraft draft, CanvasGroup cover,
            CanvasGroup container)
        {
            var serialized = new SerializedObject(hub);
            var tweeners = Require(serialized, HubTweenersField);
            tweeners.arraySize = 2;
            tweeners.GetArrayElementAtIndex(0).managedReferenceValue = new CanvasOpacityLogic();
            tweeners.GetArrayElementAtIndex(1).managedReferenceValue = new CanvasOpacityLogic();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized.Update();

            tweeners = Require(serialized, HubTweenersField);
            FillOpacity(tweeners.GetArrayElementAtIndex(0), draft.CoverTween, 0f, CoverBackDelay, true, cover);
            FillOpacity(tweeners.GetArrayElementAtIndex(1), draft.ContainerTween, 0f, 0f, false, container);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Raycast в конечной точке включён всегда; в начале и в движении — по raycastOnStart
        private static void FillOpacity(SerializedProperty logic, TweenPreset preset, float offset, float offsetBack,
            bool raycastOnStart, CanvasGroup group)
        {
            RequireRelative(logic, OffsetField).floatValue = offset;
            RequireRelative(logic, OffsetBackField).floatValue = offsetBack;
            RequireRelative(logic, PresetField).objectReferenceValue = preset;
            RequireRelative(logic, RaycastOnStartField).boolValue = raycastOnStart;
            RequireRelative(logic, RaycastOnEndField).boolValue = true;

            var groups = RequireRelative(logic, CanvasGroupField);
            groups.arraySize = 1;
            groups.GetArrayElementAtIndex(0).objectReferenceValue = group;
        }

        private static void FillInterface(UserInterface view, string presetGuid, TweenerHub hub)
        {
            var serialized = new SerializedObject(view);
            Require(serialized, InterfacePresetField).stringValue = presetGuid;
            var tweeners = Require(serialized, InterfaceTweenersField);
            tweeners.arraySize = 1;
            tweeners.GetArrayElementAtIndex(0).objectReferenceValue = hub;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Ассет пресета интерфейса с именем записи <paramref name="name"/>; возвращает его GUID записи (генерирует сам
        /// пресет при создании). Поля записи читаются и пишутся через SerializedObject: сборке не нужны базовые типы
        /// пресета.
        /// </summary>
        private static string CreatePreset(string path, string name)
        {
            var preset = ScriptableObject.CreateInstance(typeof(UserInterfacePreset));
            var serialized = new SerializedObject(preset);
            Require(serialized, RecordNameField).stringValue = name;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            return Require(serialized, RecordGuidField).stringValue;
        }

        // Пометка — та же, что пункт «Mark as DatabasePreset»: запись в Addressables, метка и группа базы
        private static void MarkAsDatabasePreset(string path)
        {
#if ENABLE_ADDRESSABLES
            if (!DatabasePresetAddressables.IsDriverActive)
                return;

            try
            {
                var skipped = new List<string>();
                DatabasePresetAddressables.MarkAsDatabasePresets(new[] { path }, skipped);
                if (skipped.Count > 0)
                    Debug.LogWarning($"{LogPrefix} Пресет не помечен для базы данных:\n{string.Join("\n", skipped)}");
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogPrefix} Пресет {path} не помечен для базы данных: {e.Message} " +
                                 "Пометить вручную — пункт «Mark as DatabasePreset».",
                    AssetDatabase.LoadMainAssetAtPath(path));
            }
#endif
        }

        private static SerializedProperty Require(SerializedObject serialized, string path) =>
            serialized.FindProperty(path) ?? throw new InvalidOperationException(
                $"{LogPrefix} У {serialized.targetObject.GetType().Name} не найдено поле «{path}».");

        private static SerializedProperty RequireRelative(SerializedProperty property, string path) =>
            property.FindPropertyRelative(path) ?? throw new InvalidOperationException(
                $"{LogPrefix} У {property.managedReferenceFullTypename} не найдено поле «{path}».");
    }
}
