using UnityEngine;
using Vortex.Unity.TextureProcessingSystem;

namespace Vortex.Sdk.BannersSystem.Readers
{
    public abstract partial class BannerImageReader
    {
        /// <summary>
        /// Прочитать картинку из значения поля записи: байты наследника → текстура PNG/JPG.
        /// </summary>
        /// <param name="value">Значение поля картинки записи.</param>
        /// <param name="texture">При успехе — текстура; принадлежит вызывающему, освобождается им. При отказе —
        /// <c>null</c>.</param>
        /// <param name="error">При отказе — причина для лога; при успехе — <c>null</c>.</param>
        /// <returns><c>false</c> — картинки нет (отказ всему набору).</returns>
        /// <remarks>
        /// Декодирование — общее (<see cref="TextureExtDecode.TryGetTexture(byte[], out Texture2D, out string, bool)"/>):
        /// без копии для чтения на процессоре; при сбое созданная текстура уничтожается. Исключение наследника
        /// пробрасывается (текстуры ещё нет).
        /// </remarks>
        public bool TryRead(string value, out Texture2D texture, out string error)
        {
            texture = null;
            return TryGetBytes(value, out var bytes, out error) && bytes.TryGetTexture(out texture, out error);
        }
    }
}
