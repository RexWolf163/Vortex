using System;
using System.Collections.Generic;
using System.Text;
using Vortex.Core.NetworkSystem.Driver;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Текст логов сети: маскирование значений заголовков, параметров адреса и полей тела-формы по списку
    /// имён, обрезка тел, пометка файловых сегментов.
    /// </summary>
    /// <remarks>JSON-тела, тело ответа и путь адреса не разбираются и не скрываются.</remarks>
    internal static class LogController
    {
        private const string Hidden = "***";
        private const string FileMark = "<файл>";

        /// <summary>Наименьшая длина значения, которое заменяется в тексте сообщений.</summary>
        private const int MinSecretLength = 4;

        /// <summary>Наибольшее число байт UTF-8 на один символ строки.</summary>
        private const int MaxBytesPerChar = 4;

        /// <summary>Адрес для лога: значения параметров из списка имён заменены.</summary>
        internal static string MaskUrl(string url, IReadOnlyList<string> maskedNames)
        {
            var queryStart = url.IndexOf('?');
            return queryStart < 0
                ? url
                : url.Substring(0, queryStart + 1) + MaskPairs(url.Substring(queryStart + 1), maskedNames);
        }

        /// <summary>
        /// Имена, значения которых скрываются у попытки: список из настроек и имена заголовков, выданных
        /// провайдером авторизации, — они скрываются всегда. Без заголовков авторизации — сам список настроек.
        /// </summary>
        internal static IReadOnlyList<string> JoinNames(IReadOnlyList<string> maskedNames,
            IReadOnlyList<KeyValuePair<string, string>> authHeaders)
        {
            if (authHeaders == null)
                return maskedNames;
            var names = new List<string>(maskedNames);
            foreach (var header in authHeaders)
                names.Add(header.Key);
            return names;
        }

        /// <summary>Заголовки для лога одной строкой: значения из списка имён заменены.</summary>
        internal static string MaskHeaders(IReadOnlyDictionary<string, string> headers,
            IReadOnlyList<string> maskedNames)
        {
            var builder = new StringBuilder();
            foreach (var header in headers)
            {
                if (builder.Length > 0)
                    builder.Append("; ");
                builder.Append(header.Key).Append(": ")
                    .Append(IsMasked(header.Key, maskedNames) ? Hidden : header.Value);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Тело запроса для лога: сегменты из памяти — текстом UTF-8 до заданной длины, файловые — пометкой.
        /// У тела-формы значения полей из списка имён заменены. Длина 0 — <c>null</c>: тела в лог не пишутся.
        /// </summary>
        /// <param name="segments">Сегменты подготовленного тела.</param>
        /// <param name="isForm">Тело — форма «имя=значение&amp;…».</param>
        /// <param name="maskedNames">Имена, значения которых скрываются.</param>
        /// <param name="maxLength">Наибольшая длина текста тела в логе.</param>
        internal static string DescribeBody(IReadOnlyList<BodySegment> segments, bool isForm,
            IReadOnlyList<string> maskedNames, int maxLength)
        {
            if (maxLength == 0)
                return null;

            var builder = new StringBuilder();
            foreach (var segment in segments)
            {
                if (builder.Length > maxLength)
                    break;
                if (segment.Bytes == null)
                    builder.Append(FileMark);
                else if (isForm)
                    // Форма маскируется по целым парам, поэтому читается целиком: она вся в памяти
                    builder.Append(MaskPairs(Encoding.UTF8.GetString(segment.Bytes), maskedNames));
                else
                    builder.Append(Decode(segment.Bytes, maxLength));
            }

            return Cut(builder.ToString(), maxLength);
        }

        /// <summary>
        /// Тело ответа для лога: из памяти — текстом UTF-8 до заданной длины, из файла — пометкой.
        /// Длина 0 — <c>null</c>: тела в лог не пишутся.
        /// </summary>
        internal static string DescribeBody(byte[] bytes, string filePath, int maxLength)
        {
            if (maxLength == 0)
                return null;
            if (filePath != null)
                return FileMark;
            return bytes == null ? string.Empty : Cut(Decode(bytes, maxLength), maxLength);
        }

        /// <summary>
        /// Значения, которые нельзя показывать в сообщениях: значения заголовков и параметров адреса
        /// из списка скрываемых имён. От длинных к коротким: значение, входящее в другое, не оставит
        /// от него видимого остатка.
        /// </summary>
        internal static List<string> CollectSecrets(IReadOnlyDictionary<string, string> headers, string url,
            IReadOnlyList<string> maskedNames)
        {
            var secrets = new List<string>();
            foreach (var header in headers)
                if (IsMasked(header.Key, maskedNames) && !string.IsNullOrEmpty(header.Value))
                    secrets.Add(header.Value);

            var queryStart = url.IndexOf('?');
            if (queryStart >= 0)
                foreach (var piece in url.Substring(queryStart + 1).Split('&'))
                {
                    var separator = piece.IndexOf('=');
                    if (separator < 0 || separator == piece.Length - 1
                                      || !IsMasked(Uri.UnescapeDataString(piece.Substring(0, separator)),
                                          maskedNames))
                        continue;
                    var value = piece.Substring(separator + 1);
                    secrets.Add(value);
                    secrets.Add(Uri.UnescapeDataString(value));
                }

            secrets.Sort((left, right) => right.Length.CompareTo(left.Length));
            return secrets;
        }

        /// <summary>
        /// Заменить в тексте перечисленные значения. Пустой текст и пустой список — без изменений.
        /// Значения короче <see cref="MinSecretLength"/> символов не заменяются: замена такого значения
        /// по всему тексту портит сообщение, а совпадает оно чаще всего случайно.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="secrets">Скрываемые значения, от длинных к коротким.</param>
        internal static string MaskValues(string text, IReadOnlyList<string> secrets)
        {
            if (string.IsNullOrEmpty(text) || secrets == null)
                return text;
            foreach (var secret in secrets)
            {
                if (secret.Length < MinSecretLength)
                    break;
                text = text.Replace(secret, Hidden);
            }

            return text;
        }

        /// <summary>Пары «имя=значение», разделённые «&amp;»: значения имён из списка заменены.</summary>
        private static string MaskPairs(string pairs, IReadOnlyList<string> maskedNames)
        {
            var builder = new StringBuilder(pairs.Length);
            var first = true;
            foreach (var piece in pairs.Split('&'))
            {
                if (!first)
                    builder.Append('&');
                first = false;
                var separator = piece.IndexOf('=');
                if (separator >= 0 && IsMasked(Uri.UnescapeDataString(piece.Substring(0, separator)), maskedNames))
                    builder.Append(piece, 0, separator + 1).Append(Hidden);
                else
                    builder.Append(piece);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Текст UTF-8 из начала тела: читается не больше байт, чем нужно на заданную длину и один символ
        /// сверх неё — по нему видно, что тело обрезано.
        /// </summary>
        private static string Decode(byte[] bytes, int maxLength)
        {
            var count = (int)Math.Min(bytes.Length, ((long)maxLength + 1) * MaxBytesPerChar);
            return Encoding.UTF8.GetString(bytes, 0, count);
        }

        private static string Cut(string text, int maxLength) =>
            text.Length <= maxLength ? text : text.Substring(0, maxLength) + "…";

        private static bool IsMasked(string name, IReadOnlyList<string> maskedNames)
        {
            foreach (var masked in maskedNames)
                if (string.Equals(masked, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
