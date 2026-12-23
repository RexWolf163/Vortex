#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.TextureProcessingSystem.Editor
{
    /// <summary>
    /// Файл картинки проекта: можно ли его менять и почему нет.
    /// </summary>
    internal sealed class TextureFile
    {
        public readonly string Path;

        /// <summary>Размер в самом файле, а не после импорта: Max Size на него не влияет.</summary>
        public readonly Vector2Int Size;

        /// <summary>Почему файл нельзя менять; <c>null</c> — можно.</summary>
        public readonly string Refusal;

        public TextureFile(string path)
        {
            Path = path;
            if (!IsSupported(path))
            {
                Refusal = "формат не PNG и не JPG";
                return;
            }

            var importer = Importer;
            importer.GetSourceTextureWidthAndHeight(out var width, out var height);
            Size = new Vector2Int(width, height);
            Refusal = FindMarkup(path, importer);
        }

        public TextureImporter Importer => (TextureImporter)AssetImporter.GetAtPath(Path);

        public static bool IsSupported(string path) => IsJpg(path) || HasExtension(path, ".png");

        public static bool IsJpg(string path) => HasExtension(path, ".jpg") || HasExtension(path, ".jpeg");

        private static bool HasExtension(string path, string extension) =>
            path.EndsWith(extension, StringComparison.OrdinalIgnoreCase);

        // Разметка по пикселям: после смены размера она укажет не туда
        private static string FindMarkup(string path, TextureImporter importer)
        {
            if (IsSpinePage(path))
                return "страница атласа Spine";

            if (importer.textureType != TextureImporterType.Sprite)
                return null;
            if (importer.spriteImportMode == SpriteImportMode.Multiple)
                return "нарезка на несколько спрайтов";
            return importer.spriteBorder != Vector4.zero ? "рамки 9-slice" : null;
        }

        // Атлас Spine лежит рядом со страницами и называет их отдельными строками
        private static bool IsSpinePage(string path)
        {
            var name = System.IO.Path.GetFileName(path);
            return Directory.GetFiles(System.IO.Path.GetDirectoryName(path))
                .Where(file => HasExtension(file, ".atlas.txt") || HasExtension(file, ".atlas"))
                .Any(file => File.ReadLines(file).Any(line => line.Trim() == name));
        }
    }
}
#endif
