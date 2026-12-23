using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace Vortex.Unity.TextureProcessingSystem
{
    /// <summary>
    /// Расширение функционала работы с текстурами
    /// </summary>
    public static class TextureExtBase64
    {
        /// <summary>
        /// Кодирование текстуры в строку
        /// </summary>
        /// <param name="texture"></param>
        /// <param name="encodingRules"></param>
        /// <param name="compress">Дополнительно сжать GZip. <see cref="TextureExtDecode"/> такие строки не читает:
        /// распаковка — на вызывающем.</param>
        /// <returns></returns>
        public static string TextureToBase64(this Texture2D texture,
            TextureEncodingRules encodingRules = TextureEncodingRules.PNG,
            bool compress = false)
        {
            try
            {
                if (!texture.isReadable)
                    throw new Exception("Texture is not readable");

                var bytes = EncodeTexture(texture, encodingRules);
                if (compress)
                    bytes = Compress(bytes);
                return Convert.ToBase64String(bytes);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TextureConverter] TextureToBase64 failed: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Перевод текстуры в форму byte[] по указанным правилам сжатия 
        /// </summary>
        /// <param name="texture">Исходная текстура</param>
        /// <param name="encodingRules">Правила кодирования</param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        private static byte[] EncodeTexture(Texture2D texture, TextureEncodingRules encodingRules)
        {
            if (texture == null)
                throw new ArgumentNullException(nameof(texture));

            return encodingRules switch
            {
                TextureEncodingRules.PNG => texture.EncodeToPNG(),
                TextureEncodingRules.JPEGLow => texture.EncodeToJPG(25),
                TextureEncodingRules.JPEGMedium => texture.EncodeToJPG(50),
                TextureEncodingRules.JPEGHigh => texture.EncodeToJPG(75),
                TextureEncodingRules.JPEGMax => texture.EncodeToJPG(100),
                _ => throw new ArgumentOutOfRangeException(nameof(encodingRules), $"Unknown encoding: {encodingRules}")
            };
        }

        private static byte[] Compress(byte[] data)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionLevel.Optimal))
                gzip.Write(data, 0, data.Length);
            return output.ToArray();
        }
    }
}