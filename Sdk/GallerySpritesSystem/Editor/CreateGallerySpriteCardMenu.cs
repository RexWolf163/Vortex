using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Vortex.Sdk.GallerySpritesSystem.Presets;
using Vortex.Unity.AssetCacheSystem;
using Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor;

namespace Vortex.Sdk.GallerySpritesSystem.Editor
{
    /// <summary>
    /// Пункт «Vortex/Create Gallery Sprite Card» контекстного меню ассетов (окно Project): на каждый выделенный спрайт —
    /// пресет арт-карточки с полноэкранной картинкой ленивой подгрузкой (<see cref="AddressableAssetHandle{T}"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Путь пресета спрашивается диалогом: один спрайт — файл (по умолчанию рядом со спрайтом, имя — имя спрайта),
    /// несколько — папка, файлы называются именами спрайтов. Файл по пути уже есть — этот спрайт пропускается, файл не
    /// трогается.
    /// </para>
    /// <para>
    /// Карточка: имя записи — имя спрайта, тип — Singleton, превью (<c>Icon</c>) не заполняется. Спрайт вне Addressables
    /// становится записью группы по умолчанию. Пресет помечается записью базы, если активен Addressables-драйвер базы и
    /// метки базы заданы; иначе — предупреждение, пометка остаётся разработчику.
    /// </para>
    /// <para>
    /// Спрайт — выделенный спрайт или текстура с одним спрайтом; у текстуры с несколькими спрайтами выделять сами
    /// спрайты. Итог — в консоль.
    /// </para>
    /// </remarks>
    public static class CreateGallerySpriteCardMenu
    {
        private const string MenuPath = "Assets/Vortex/Create Gallery Sprite Card";
        private const string LogTag = "[CreateGallerySpriteCard]";
        private const string NameField = "nameRecord";
        private const string FullscreenField = "fullscreen";
        private const string ReferenceField = "reference";

        [MenuItem(MenuPath, false, 2001)]
        private static void CreateFromSelection()
        {
            var sprites = CollectSprites(Selection.objects, out var skipped);
            if (sprites.Count == 0)
            {
                Debug.LogWarning($"{LogTag} В выделении нет спрайтов.\n{string.Join("\n", skipped)}");
                return;
            }

            var paths = AskPaths(sprites);
            if (paths == null)
                return;

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError($"{LogTag} Addressable Asset Settings не созданы — ленивую подгрузку указать не на что.");
                return;
            }

            var created = new List<string>();
            for (var i = 0; i < sprites.Count; i++)
            {
                var error = Create(sprites[i], paths[i], settings);
                if (error == null)
                    created.Add(paths[i]);
                else
                    skipped.Add($"{AssetDatabase.GetAssetPath(sprites[i])} ({sprites[i].name}) — {error}");
            }

            AssetDatabase.SaveAssets();
            MarkForDatabase(created, skipped);

            if (created.Count > 0)
                Debug.Log($"{LogTag} Создано карточек: {created.Count}.\n{string.Join("\n", created)}");
            if (skipped.Count > 0)
                Debug.LogWarning($"{LogTag} Пропущено: {skipped.Count}.\n{string.Join("\n", skipped)}");
        }

        [MenuItem(MenuPath, true)]
        private static bool CanCreateFromSelection() =>
            Selection.objects.Any(o => o is Sprite || o is Texture2D && LoadSprites(o).Count > 0);

        // Спрайты выделения без повторов: выделенный спрайт или единственный спрайт выделенной текстуры.
        private static List<Sprite> CollectSprites(Object[] selection, out List<string> skipped)
        {
            skipped = new List<string>();
            var result = new List<Sprite>();
            foreach (var item in selection)
            {
                if (item is Sprite sprite)
                {
                    if (!result.Contains(sprite))
                        result.Add(sprite);
                    continue;
                }

                if (!(item is Texture2D))
                    continue;

                var sprites = LoadSprites(item);
                if (sprites.Count == 1)
                {
                    if (!result.Contains(sprites[0]))
                        result.Add(sprites[0]);
                }
                else if (sprites.Count > 1)
                {
                    skipped.Add($"{AssetDatabase.GetAssetPath(item)} — в текстуре несколько спрайтов: выделите нужные спрайты");
                }
            }

            return result;
        }

        private static List<Sprite> LoadSprites(Object texture) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(texture)).OfType<Sprite>().ToList();

        // Пути пресетов по спрайтам; null — диалог отменён или выбрана папка вне проекта.
        private static List<string> AskPaths(List<Sprite> sprites)
        {
            var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(sprites[0]))?.Replace('\\', '/');
            if (sprites.Count == 1)
            {
                var path = EditorUtility.SaveFilePanelInProject("Create Gallery Sprite Card", sprites[0].name, "asset",
                    "Куда сохранить пресет арт-карточки", folder);
                return string.IsNullOrEmpty(path) ? null : new List<string> { path };
            }

            var absolute = EditorUtility.SaveFolderPanel("Create Gallery Sprite Cards: папка пресетов", folder, "");
            if (string.IsNullOrEmpty(absolute))
                return null;

            var root = Path.GetFullPath(Application.dataPath).Replace('\\', '/');
            absolute = Path.GetFullPath(absolute).Replace('\\', '/');
            if (absolute != root && !absolute.StartsWith(root + "/"))
            {
                Debug.LogError($"{LogTag} Папка {absolute} вне Assets проекта — карточки не созданы.");
                return null;
            }

            var relative = "Assets" + absolute.Substring(root.Length);
            return sprites.Select(sprite => $"{relative}/{sprite.name}.asset").ToList();
        }

        // Пресет карточки по пути; текст ошибки или null.
        private static string Create(Sprite sprite, string path, UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                return $"файл {path} уже есть — не тронут";

            var textureGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprite));
            if (settings.FindAssetEntry(textureGuid, true) == null &&
                settings.CreateOrMoveEntry(textureGuid, settings.DefaultGroup, false, false) == null)
                return "не удалось сделать текстуру спрайта записью Addressables";

            var reference = new AssetReference(textureGuid);
            if (!reference.SetEditorSubObject(sprite))
                return "не удалось указать спрайт в ссылке Addressables";

            var preset = ScriptableObject.CreateInstance<GallerySpriteCardPreset>();
            AssetDatabase.CreateAsset(preset, path);

            var serialized = new SerializedObject(preset);
            serialized.FindProperty(NameField).stringValue = sprite.name;
            var fullscreen = serialized.FindProperty(FullscreenField);
            fullscreen.managedReferenceValue = new AddressableAssetHandle<Sprite>();
            fullscreen.FindPropertyRelative(ReferenceField).boxedValue = reference;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(preset);
            return null;
        }

        // Пометка созданных пресетов записями базы — штатным правилом Addressables-драйвера базы.
        private static void MarkForDatabase(List<string> paths, List<string> skipped)
        {
            if (paths.Count == 0)
                return;

            if (!DatabasePresetAddressables.IsDriverActive || DatabasePresetAddressables.Labels.Length == 0)
            {
                Debug.LogWarning($"{LogTag} Пресеты не помечены записями базы: Addressables-драйвер базы не активен или " +
                                 "метки базы не заданы. Пометьте их сами (драйвер Resources — папка Resources/Database).");
                return;
            }

            try
            {
                DatabasePresetAddressables.MarkAsDatabasePresets(paths, skipped);
            }
            catch (System.InvalidOperationException e)
            {
                Debug.LogError($"{LogTag} Пресеты не помечены записями базы: {e.Message}");
            }
        }
    }
}
