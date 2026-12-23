#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Vortex.Unity.TextureProcessingSystem.Editor
{
    /// <summary>
    /// Перезапись файла картинки в его же формате. У спрайта Pixels Per Unit меняется вместе с масштабом: размер на
    /// сцене прежний.
    /// </summary>
    internal static class TextureFileRewriter
    {
        private const int JpgQuality = 95;

        public static void Rewrite(TextureFile file, ResizePlan plan)
        {
            var importer = file.Importer;
            File.WriteAllBytes(file.Path, Process(file, plan, importer.DoesSourceTextureHaveAlpha()));

            if (importer.textureType == TextureImporterType.Sprite && plan.Scale < 1f)
            {
                importer.spritePixelsPerUnit *= plan.Scale;
                importer.SaveAndReimport();
            }
            else
                AssetDatabase.ImportAsset(file.Path, ImportAssetOptions.ForceUpdate);
        }

        private static byte[] Process(TextureFile file, ResizePlan plan, bool hasAlpha)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D result = null;
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(file.Path)))
                    throw new InvalidOperationException($"Картинка не прочитана: {file.Path}");
                if (source.width != file.Size.x || source.height != file.Size.y)
                    throw new InvalidOperationException(
                        $"{file.Path}: размер файла {source.width}x{source.height}, ожидался {file.Size.x}x{file.Size.y}");

                result = TextureProcessor.Resize(source, plan);
                if (TextureFile.IsJpg(file.Path))
                    return result.EncodeToJPG(JpgQuality);
                return hasAlpha ? result.EncodeToPNG() : EncodeOpaque(result);
            }
            finally
            {
                Object.DestroyImmediate(source);
                if (result != null)
                    Object.DestroyImmediate(result);
            }
        }

        // PNG без прозрачности остаётся без неё: лишний канал сменил бы формат сжатия при импорте
        private static byte[] EncodeOpaque(Texture2D texture)
        {
            var opaque = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            try
            {
                opaque.SetPixels32(texture.GetPixels32());
                return opaque.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(opaque);
            }
        }
    }
}
#endif
