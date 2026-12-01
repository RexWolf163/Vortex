#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using Vortex.Sdk.ContentTagsSystem.Settings;

namespace Vortex.Sdk.ContentTagsSystem.Model
{
    /// <summary>
    /// Источник выпадашек с ключами тегов для инспектора. Ключи собираются из действующих ассетов настроек
    /// (внутри Resources, вне папок Editor): свободный ввод тега — тихая поломка, опечатку видно только по
    /// пропавшему контенту. Копии AssetSwap в Editor-папках не учитываются.
    /// </summary>
    public static class ContentTagsCatalog
    {
        /// <summary>Ключи всех объявленных тегов. Выражение для <c>[ValueDropdown]</c>.</summary>
        public static IEnumerable<string> EditorKeys()
        {
            var declared = new HashSet<string>();
            foreach (var path in ActivePaths())
            {
                var settings = AssetDatabase.LoadAssetAtPath<ContentSettings>(path);
                if (settings == null)
                    continue;

                foreach (var tag in settings.Tags)
                    if (tag != null && !string.IsNullOrEmpty(tag.Key) && declared.Add(tag.Key))
                        yield return tag.Key;
            }
        }

        /// <summary>
        /// Пути действующих ассетов настроек: внутри <c>Resources</c> и вне папок <c>Editor</c> — то, что попадёт
        /// в сборку.
        /// </summary>
        public static IReadOnlyList<string> ActivePaths()
        {
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(ContentSettings)}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Resources/") && !(path.StartsWith("Editor/") || path.Contains("/Editor/")))
                    paths.Add(path);
            }

            return paths;
        }
    }
}
#endif
