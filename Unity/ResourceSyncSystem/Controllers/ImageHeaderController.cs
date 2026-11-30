#if USING_VORTEX_RESOURCE_SYNC
namespace Vortex.Unity.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Формат и стороны картинки по заголовку, без декодирования: PNG (блок IHDR) и JPEG базовый, расширенный
    /// последовательный и прогрессивный (SOF0–SOF2, 8 бит). Прочие варианты JPEG — неудача: декодер движка может
    /// их не открыть.
    /// </summary>
    /// <remarks>
    /// Проверяется только заголовок: тело с верным заголовком и битыми данными пройдёт — его отсеет показ
    /// («не декодировалось»). Любое чтение — в границах массива: выход за конец — неудача, не исключение.
    /// </remarks>
    internal static class ImageHeaderController
    {
        private const string NotImage = "Тело ответа — не PNG и не JPG.";
        private const string BrokenPng = "Повреждённый заголовок PNG.";
        private const string BrokenJpeg = "Повреждённый заголовок JPEG.";
        private const string UnsupportedJpeg = "Неподдерживаемый вариант JPEG.";
        private const string ZeroSide = "Нулевая сторона картинки.";

        /// <summary>Прочитать стороны PNG или JPEG. <c>false</c> — не картинка поддерживаемого вида; причина — в <paramref name="error"/>.</summary>
        internal static bool TryReadSize(byte[] bytes, out int width, out int height, out string error)
        {
            width = 0;
            height = 0;
            if (IsPng(bytes))
                return TryReadPng(bytes, out width, out height, out error);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8)
                return TryReadJpeg(bytes, out width, out height, out error);

            error = NotImage;
            return false;
        }

        private static bool IsPng(byte[] b) =>
            b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
            && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;

        // Сигнатура (0–7), длина IHDR = 13 (8–11), тип «IHDR» (12–15), ширина (16–19), высота (20–23), BE.
        private static bool TryReadPng(byte[] b, out int width, out int height, out string error)
        {
            width = 0;
            height = 0;
            if (b.Length < 24 || ReadUInt32(b, 8) != 13
                              || b[12] != 0x49 || b[13] != 0x48 || b[14] != 0x44 || b[15] != 0x52)
            {
                error = BrokenPng;
                return false;
            }

            var w = ReadUInt32(b, 16);
            var h = ReadUInt32(b, 20);
            if (w > int.MaxValue || h > int.MaxValue)
            {
                error = BrokenPng;
                return false;
            }

            return CheckSides((int)w, (int)h, out width, out height, out error);
        }

        // Сегменты после FF D8: маркер FF xx (заполнители FF пропускаются); без длины — 01, D0–D7; иначе длина BE16
        // (включает себя). SOF0–SOF2: от байта FF маркера — длина +2, точность +4, высота +5, ширина +7.
        private static bool TryReadJpeg(byte[] b, out int width, out int height, out string error)
        {
            width = 0;
            height = 0;
            var pos = 2;
            while (true)
            {
                if (pos >= b.Length || b[pos] != 0xFF)
                    return Fail(BrokenJpeg, out error);
                while (pos < b.Length && b[pos] == 0xFF)
                    pos++;
                if (pos >= b.Length)
                    return Fail(BrokenJpeg, out error);

                var marker = b[pos];
                var start = pos - 1;
                pos++;
                if (marker == 0x00 || marker == 0xD9 || marker == 0xDA)
                    return Fail(BrokenJpeg, out error);
                if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                    continue;

                if (pos + 2 > b.Length)
                    return Fail(BrokenJpeg, out error);
                var length = (b[pos] << 8) | b[pos + 1];
                if (length < 2 || pos + length > b.Length)
                    return Fail(BrokenJpeg, out error);

                if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                {
                    if (marker > 0xC2)
                        return Fail(UnsupportedJpeg, out error);
                    if (length < 8 || b[start + 4] != 8)
                        return Fail(length < 8 ? BrokenJpeg : UnsupportedJpeg, out error);

                    var h = (b[start + 5] << 8) | b[start + 6];
                    var w = (b[start + 7] << 8) | b[start + 8];
                    return CheckSides(w, h, out width, out height, out error);
                }

                pos += length;
            }
        }

        private static bool CheckSides(int w, int h, out int width, out int height, out string error)
        {
            width = w;
            height = h;
            if (w > 0 && h > 0)
            {
                error = null;
                return true;
            }

            error = ZeroSide;
            return false;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }

        private static uint ReadUInt32(byte[] b, int offset) =>
            ((uint)b[offset] << 24) | ((uint)b[offset + 1] << 16) | ((uint)b[offset + 2] << 8) | b[offset + 3];
    }
}
#endif
