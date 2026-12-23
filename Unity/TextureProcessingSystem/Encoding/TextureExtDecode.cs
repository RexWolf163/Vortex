using System;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Object = UnityEngine.Object;

namespace Vortex.Unity.TextureProcessingSystem
{
    /// <summary>
    /// Текстура из строкового значения или байтов PNG/JPG и спрайт на всю текстуру.
    /// </summary>
    /// <remarks>
    /// Ожидаемый отказ (нет данных, не PNG/JPG) — <c>false</c> с причиной для лога; сами методы не логируют. Созданные
    /// текстура и спрайт принадлежат вызывающему: он их и уничтожает (спрайт, затем текстуру). При отказе созданное
    /// уничтожается здесь. Синхронно, главный поток.
    /// </remarks>
    public static class TextureExtDecode
    {
        /// <summary>Получить текстуру из строкового значения: <see cref="StringExtFile.TryGetFile"/>, затем
        /// декодирование.</summary>
        /// <param name="value">Значение: base64 байтов PNG/JPG или ссылка на файл.</param>
        /// <param name="texture">При успехе — текстура вызывающего; при отказе — <c>null</c>.</param>
        /// <param name="error">При отказе — причина для лога; при успехе — <c>null</c>.</param>
        /// <param name="markNonReadable"><c>true</c> — без копии для чтения на процессоре (экономия памяти; текстуру
        /// нельзя потом перекодировать).</param>
        public static bool TryGetTexture(this string value, out Texture2D texture, out string error,
            bool markNonReadable = true)
        {
            texture = null;
            return value.TryGetFile(out var bytes, out error) && bytes.TryGetTexture(out texture, out error, markNonReadable);
        }

        /// <summary>Декодировать байты PNG/JPG в новую текстуру.</summary>
        /// <param name="bytes">Байты картинки.</param>
        /// <param name="texture">При успехе — текстура вызывающего; при отказе — <c>null</c>.</param>
        /// <param name="error">При отказе — причина для лога; при успехе — <c>null</c>.</param>
        /// <param name="markNonReadable"><c>true</c> — без копии для чтения на процессоре.</param>
        public static bool TryGetTexture(this byte[] bytes, out Texture2D texture, out string error,
            bool markNonReadable = true)
        {
            texture = null;
            var created = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool loaded;
            try
            {
                loaded = created.LoadImage(bytes, markNonReadable);
            }
            catch (Exception exception)
            {
                Object.Destroy(created);
                error = $"картинка не декодирована: {exception.Message}";
                return false;
            }

            if (!loaded)
            {
                Object.Destroy(created);
                error = "картинка не PNG/JPG";
                return false;
            }

            texture = created;
            error = null;
            return true;
        }

        /// <summary>
        /// Спрайт на всю текстуру: центр, 100 пикселей на единицу, без отступа, полный прямоугольник; режим
        /// повторения текстуры — <see cref="TextureWrapMode.Clamp"/> (без кромки соседнего края).
        /// </summary>
        /// <remarks>Спрайт не владеет текстурой: уничтожать оба — спрайт, затем текстуру.</remarks>
        public static Sprite CreateSprite(this Texture2D texture)
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect);
        }
    }
}
