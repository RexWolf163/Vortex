#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Text;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// Провайдер вида «текст» из комплекта: удачное тело ответа — текст UTF-8 (BOM пропускается, пустое тело —
    /// пустая строка); 304 — прежняя запись; иначе — неудача.
    /// </summary>
    /// <remarks>
    /// Удача и 304 определяются итогом сети (<c>Success</c>, <c>NotModified</c>), не кодом: итог «превышен размер»
    /// приходит с кодом 2xx и обрезанным телом. Байты не UTF-8 — неудача. Кодировка из <c>Content-Type</c> не
    /// учитывается. Своих полей нет, аргумент запуска не используется.
    /// </remarks>
    [Serializable]
    public sealed class StringProvider : ResourceProvider<TextContent>
    {
        private static readonly UTF8Encoding StrictUtf8 = new(false, true);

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
                    return Decode(completed.Result.Bytes);
                case QueryOutcome.NotModified:
                    return cached != null
                        ? ResourceParseResult.Success(cached)
                        : ResourceParseResult.Failed("Ответ 304 без прежней записи.");
                default:
                    return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");
            }
        }

        private static ResourceParseResult Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return ResourceParseResult.Success(string.Empty);

            var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            try
            {
                return ResourceParseResult.Success(StrictUtf8.GetString(bytes, offset, bytes.Length - offset));
            }
            catch (DecoderFallbackException)
            {
                return ResourceParseResult.Failed("Тело ответа — не текст UTF-8.");
            }
        }
    }
}
#endif
