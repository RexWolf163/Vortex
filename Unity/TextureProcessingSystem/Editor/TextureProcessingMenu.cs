#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.TextureProcessingSystem.Editor
{
    /// <summary>
    /// Команды контекстного меню для выделенных картинок. Файлы меняются только после подтверждения в
    /// <see cref="TextureProcessingWindow"/>; папки в выделении не раскрываются.
    /// </summary>
    internal static class TextureProcessingMenu
    {
        private const string Root = "Assets/Vortex/Textures/";
        private const string CropItem = Root + "Crop to Multiple of 4";
        private const string HalfItem = Root + "Downscale ×2";
        private const string QuarterItem = Root + "Downscale ×4";
        private const string ResizeItem = Root + "Resize to…";

        [MenuItem(CropItem, false, 1010)]
        private static void Crop() =>
            TextureProcessingWindow.Open("Подрезка до кратности 4", CollectFiles(), ResizePlan.ToMultipleOf4);

        [MenuItem(HalfItem, false, 1011)]
        private static void DownscaleHalf() =>
            TextureProcessingWindow.Open("Уменьшение в 2 раза", CollectFiles(), size => ResizePlan.ByFactor(size, 2f));

        [MenuItem(QuarterItem, false, 1012)]
        private static void DownscaleQuarter() =>
            TextureProcessingWindow.Open("Уменьшение в 4 раза", CollectFiles(), size => ResizePlan.ByFactor(size, 4f));

        [MenuItem(ResizeItem, false, 1013)]
        private static void Resize() => TextureProcessingWindow.OpenResize("Сжатие до размера", CollectFiles());

        [MenuItem(CropItem, true)]
        [MenuItem(HalfItem, true)]
        [MenuItem(QuarterItem, true)]
        [MenuItem(ResizeItem, true)]
        private static bool Validate() => SelectedTextures().Any(TextureFile.IsSupported);

        private static List<TextureFile> CollectFiles() =>
            SelectedTextures().Select(path => new TextureFile(path)).ToList();

        private static IEnumerable<string> SelectedTextures() => Selection.assetGUIDs
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Texture2D));
    }
}
#endif
