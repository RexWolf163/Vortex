#if USING_VORTEX_RESOURCE_SYNC
using System;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// Провайдер вида «текстура» из комплекта: удачное тело — картинка PNG или JPG со сторонами не больше предела;
    /// значение — base64 исходных байтов или, с <c>storeInFile</c>, ссылка <c>rsfile:&lt;sha256&gt;</c> на файл
    /// хранилища (обе формы читает <c>ResourceSpriteView</c>); 304 — прежняя запись.
    /// </summary>
    /// <remarks>
    /// Формат и стороны проверяются по заголовку, без декодирования (огромная картинка не занимает память);
    /// сигнатура проверяется и при пределе 0. Удача и 304 — по итогу сети, не по коду. Аргумент запуска не
    /// используется.
    /// </remarks>
    [Serializable]
    public sealed class TextureProvider : ResourceProvider<TextureContent>
    {
        [SerializeField, Min(0), Tooltip("Предел стороны картинки в пикселях. 0 — без предела.")]
        private int maxSide;

        [SerializeField, Tooltip("Хранить картинку отдельным файлом, в записи — ссылка rsfile:<sha256>. " +
                                 "Выключено — base64 в записи.")]
        private bool storeInFile;

        /// <inheritdoc />
        protected override void CreateQuery(Query query, string data)
        {
        }

        /// <inheritdoc />
        public override ResourceParseResult Parse(Query completed, string data, string cached)
        {
            switch (completed.Outcome.Value)
            {
                case QueryOutcome.Success:
                    return Check(completed.Result.Bytes);
                case QueryOutcome.NotModified:
                    return cached != null
                        ? ResourceParseResult.Success(cached)
                        : ResourceParseResult.Failed("Ответ 304 без прежней записи.");
                default:
                    return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");
            }
        }

        private ResourceParseResult Check(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return ResourceParseResult.Failed("Пустое тело ответа — не картинка.");
            if (!ImageHeaderController.TryReadSize(bytes, out var width, out var height, out var error))
                return ResourceParseResult.Failed(error);
            if (maxSide > 0 && (width > maxSide || height > maxSide))
                return ResourceParseResult.Failed($"Картинка {width}×{height} больше предела стороны {maxSide}.");
            return ResourceParseResult.Success(storeInFile ? bytes.PutFile() : Convert.ToBase64String(bytes));
        }
    }
}
#endif
