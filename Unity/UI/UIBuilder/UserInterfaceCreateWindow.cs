using System.IO;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.UI.TweenerSystem;

namespace Vortex.Unity.UI.UIBuilder
{
    /// <summary>
    /// Пункт <c>Vortex Primitives/Create UserInterface</c> контекстного меню Hierarchy и окно его параметров:
    /// имя интерфейса, твин и цвет подложки-крышки, твин основного контейнера, префаб содержимого и, по галочке,
    /// папка нового ассета пресета интерфейса. Сборку делает <see cref="UserInterfaceBuilder"/>.
    /// Выбранные твины и папка запоминаются для следующих вызовов — у пользователя в этом проекте
    /// (<see cref="EditorUserSettings"/>, папка <c>UserSettings/</c>, в VCS не попадает).
    /// </summary>
    internal sealed class UserInterfaceCreateWindow : EditorWindow
    {
        private const string MenuPath = "GameObject/Vortex Primitives/Create UserInterface";

        private const string CoverTweenKey = "Vortex.UIBuilder.UserInterface.CoverTween";
        private const string ContainerTweenKey = "Vortex.UIBuilder.UserInterface.ContainerTween";
        private const string PresetFolderKey = "Vortex.UIBuilder.UserInterface.PresetFolder";

        /// <summary>Цвет подложки по умолчанию — белый прозрачный.</summary>
        private static readonly Color DefaultCoverColor = new(1f, 1f, 1f, 0f);

        private GameObject _parent;
        private string _name = string.Empty;
        private TweenPreset _coverTween;
        private Color _coverColor = DefaultCoverColor;
        private TweenPreset _containerTween;
        private GameObject _contentPrefab;
        private bool _createPreset;
        private DefaultAsset _presetFolder;

        [MenuItem(MenuPath, true)]
        private static bool OpenValidate() => Selection.activeGameObject != null;

        [MenuItem(MenuPath, false, 3)]
        private static void Open(MenuCommand command)
        {
            // Из контекстного меню Hierarchy пункт вызывается по разу на каждый выделенный объект
            if (command.context != null && command.context != Selection.activeGameObject)
                return;

            var parent = Selection.activeGameObject;
            if (parent == null)
                return;

            var window = CreateInstance<UserInterfaceCreateWindow>();
            window.titleContent = new GUIContent("Create UserInterface");
            window._parent = parent;
            window._coverTween = Load<TweenPreset>(CoverTweenKey);
            window._containerTween = Load<TweenPreset>(ContainerTweenKey);
            window._presetFolder = Load<DefaultAsset>(PresetFolderKey);
            window.minSize = new Vector2(380, 300);
            window.ShowUtility();
        }

        private void OnGUI()
        {
            // После перезагрузки домена родитель не восстанавливается — окно одноразовое
            if (_parent == null)
            {
                Close();
                GUIUtility.ExitGUI();
            }

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Родитель", _parent, typeof(GameObject), true);

            _name = EditorGUILayout.TextField("Название", _name);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Подложка-крышка", EditorStyles.boldLabel);
            _coverTween = TweenField(_coverTween, CoverTweenKey);
            _coverColor = EditorGUILayout.ColorField("Цвет", _coverColor);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Основной контейнер", EditorStyles.boldLabel);
            _containerTween = TweenField(_containerTween, ContainerTweenKey);
#if ENABLE_ADDRESSABLES
            _contentPrefab = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Префаб содержимого",
                    "Контейнер подгружает его из Addressables при открытии. Пусто — заполнить позже в загрузчике."),
                _contentPrefab, typeof(GameObject), false);
#endif

            EditorGUILayout.Space();
            _createPreset = EditorGUILayout.Toggle(
                new GUIContent("Создать отдельный ассет",
                    "Новый пресет интерфейса в базе данных: имя — название интерфейса, GUID сразу ставится в UserInterface."),
                _createPreset);
            if (_createPreset)
            {
                EditorGUI.BeginChangeCheck();
                _presetFolder = (DefaultAsset)EditorGUILayout.ObjectField("Папка ассета", _presetFolder,
                    typeof(DefaultAsset), false);
                if (EditorGUI.EndChangeCheck())
                    Save(PresetFolderKey, _presetFolder);
            }

            GUILayout.FlexibleSpace();

            var error = Validate();
            if (error != null)
                EditorGUILayout.HelpBox(error, MessageType.Info);

            using (new EditorGUI.DisabledScope(error != null))
            {
                if (!GUILayout.Button("Создать", GUILayout.Height(28)))
                    return;

                UserInterfaceBuilder.Create(_parent, new UserInterfaceDraft
                {
                    Name = _name.Trim(),
                    CoverTween = _coverTween,
                    CoverColor = _coverColor,
                    ContainerTween = _containerTween,
                    ContentPrefab = _contentPrefab,
                    PresetFolder = _createPreset ? AssetDatabase.GetAssetPath(_presetFolder) : null
                });
                Close();
                GUIUtility.ExitGUI();
            }
        }

        private static TweenPreset TweenField(TweenPreset value, string key)
        {
            EditorGUI.BeginChangeCheck();
            value = (TweenPreset)EditorGUILayout.ObjectField("Твинер", value, typeof(TweenPreset), false);
            if (EditorGUI.EndChangeCheck())
                Save(key, value);
            return value;
        }

        /// <summary>Причина, по которой создать нельзя; null — можно.</summary>
        private string Validate()
        {
            var name = _name.Trim();
            if (name.Length == 0)
                return "Задайте название интерфейса.";
            if (!char.IsLetter(name[0]) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "Название должно начинаться с буквы и годиться в имя файла.";
            if (_coverTween == null)
                return "Выберите твинер подложки-крышки.";
            if (_containerTween == null)
                return "Выберите твинер основного контейнера.";
            if (_contentPrefab != null && !PrefabUtility.IsPartOfPrefabAsset(_contentPrefab))
                return "Префаб содержимого — не префаб-ассет.";
            if (!_createPreset)
                return null;

            var folder = _presetFolder == null ? null : AssetDatabase.GetAssetPath(_presetFolder);
            if (folder == null || !AssetDatabase.IsValidFolder(folder))
                return "Выберите папку ассета пресета.";
            if (AssetDatabase.LoadMainAssetAtPath(UserInterfaceBuilder.GetPresetPath(folder, name)) != null)
                return $"В папке {folder} уже есть ассет «{name}».";
            return null;
        }

        private static T Load<T>(string key) where T : Object
        {
            var guid = EditorUserSettings.GetConfigValue(key);
            return string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static void Save(string key, Object asset) =>
            EditorUserSettings.SetConfigValue(key,
                asset == null ? null : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)));
    }
}
