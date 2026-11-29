using System;
using System.Collections.Generic;
using System.Text;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Body;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Подготовка тела запроса: любой из пяти видов тела → сегменты и <c>Content-Type</c>; у GET и HEAD
    /// объект раскладывается в параметры адреса.
    /// </summary>
    /// <remarks>Ошибка подготовки — ошибка программиста: fast-fail.</remarks>
    internal static class BodyController
    {
        private const string FormContentType = "application/x-www-form-urlencoded";
        private const string MultipartContentType = "multipart/form-data; boundary=";
        private const string LineBreak = "\r\n";

        /// <summary>
        /// Параметры адреса из тела — только для GET и HEAD: объект раскладывается провайдером тела.
        /// <c>null</c> — раскладывать нечего. Другой вид тела у GET и HEAD и провайдер без плоской раскладки —
        /// fast-fail.
        /// </summary>
        internal static IReadOnlyList<KeyValuePair<string, object>> GetAddressParameters(Query query,
            BodyProvider provider)
        {
            if (!IsBodiless(query.Method) || query.Body == null)
                return null;
            if (query.Body is not ObjectBody objectBody)
                throw Fail(query.Id, $"у метода {query.Method} тела нет: допустим только объект, " +
                                     "который раскладывается в параметры адреса.");
            if (!provider.CanFlatten)
                throw Fail(query.Id, $"провайдер тела {provider.GetType().Name} не умеет раскладывать объект " +
                                     $"в параметры адреса: {query.Method} с объектом невозможен.");
            return provider.Flatten(objectBody.Value);
        }

        /// <summary>
        /// Подготовить тело запроса к отправке. У GET и HEAD и у запроса без тела — <see cref="PreparedBody.Empty"/>.
        /// </summary>
        internal static PreparedBody Prepare(Query query, BodyProvider provider)
        {
            if (IsBodiless(query.Method))
                return PreparedBody.Empty;

            switch (query.Body)
            {
                case null:
                    return PreparedBody.Empty;
                case ObjectBody body:
                    return FromBytes(Serialize(query.Id, provider, body.Value));
                case BytesBody body:
                    return FromBytes(body);
                case TextBody body:
                    return FromBytes(Encoding.UTF8.GetBytes(body.Text), body.ContentType);
                case FormBody body:
                    return FromBytes(Encoding.UTF8.GetBytes(EncodeForm(body, query.Id)), FormContentType, true);
                case MultipartBody body:
                    return FromMultipart(body, query.Id);
                default:
                    throw Fail(query.Id, $"неизвестный вид тела: {query.Body.GetType().Name}.");
            }
        }

        private static bool IsBodiless(QueryMethod method) => method == QueryMethod.Get || method == QueryMethod.Head;

        private static BytesBody Serialize(int queryId, BodyProvider provider, object value)
        {
            try
            {
                return provider.Serialize(value);
            }
            catch (Exception exception)
            {
                throw Fail(queryId, $"провайдер тела {provider.GetType().Name} не сериализовал объект: " +
                                    exception.Message);
            }
        }

        private static PreparedBody FromBytes(BytesBody body) => FromBytes(body.Bytes, body.ContentType);

        private static PreparedBody FromBytes(byte[] bytes, string contentType, bool isForm = false) =>
            new(new[] { BodySegment.FromBytes(bytes) }, contentType, bytes.Length, isForm);

        /// <summary>Поля формы строкой «имя=значение&amp;…»: значения форматируются как параметры адреса.</summary>
        private static string EncodeForm(FormBody body, int queryId)
        {
            var builder = new StringBuilder();
            foreach (var field in body.Fields)
            {
                if (builder.Length > 0)
                    builder.Append('&');
                builder.Append(Uri.EscapeDataString(field.Key))
                    .Append('=')
                    .Append(Uri.EscapeDataString(UrlBuildController.FormatValue(field.Value, field.Key, queryId)));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Собрать multipart: заголовок каждой части и её содержимое — отдельными сегментами, чтобы файловая
        /// часть ушла потоком; граница генерируется.
        /// </summary>
        private static PreparedBody FromMultipart(MultipartBody body, int queryId)
        {
            var boundary = "----VortexBoundary" + Guid.NewGuid().ToString("N");
            var segments = new List<BodySegment>();
            var size = 0L;
            foreach (var part in body.Parts)
            {
                var header = new StringBuilder();
                header.Append("--").Append(boundary).Append(LineBreak)
                    .Append("Content-Disposition: form-data; name=\"").Append(EscapeQuoted(part.Name)).Append('"');
                switch (part)
                {
                    case TextPart text:
                        header.Append(LineBreak).Append(LineBreak).Append(text.Value);
                        break;
                    case BytesPart bytes:
                        AppendFileHeader(header, bytes.FileName, bytes.MimeType, queryId);
                        break;
                    case FilePart file:
                        AppendFileHeader(header, file.FileName, file.MimeType, queryId);
                        break;
                }

                size += AddText(segments, header.ToString());
                switch (part)
                {
                    case BytesPart bytes:
                        segments.Add(BodySegment.FromBytes(bytes.Bytes));
                        size += bytes.Bytes.Length;
                        break;
                    case FilePart file:
                        segments.Add(BodySegment.FromFile(file.FilePath));
                        break;
                }

                size += AddText(segments, LineBreak);
            }

            size += AddText(segments, "--" + boundary + "--" + LineBreak);
            return new PreparedBody(segments, MultipartContentType + boundary, size);
        }

        /// <summary>
        /// Дописать заголовок файловой части. Тип содержимого идёт в заголовок как есть, поэтому управляющий
        /// символ в нём — ошибка программиста.
        /// </summary>
        private static void AppendFileHeader(StringBuilder header, string fileName, string mimeType, int queryId)
        {
            if (HeaderController.HasControl(mimeType))
                throw Fail(queryId, "управляющий символ в типе содержимого части multipart.");
            header.Append("; filename=\"").Append(EscapeQuoted(fileName)).Append('"').Append(LineBreak)
                .Append("Content-Type: ").Append(mimeType).Append(LineBreak).Append(LineBreak);
        }

        /// <summary>Добавить текстовый сегмент в UTF-8 и вернуть его размер.</summary>
        private static int AddText(List<BodySegment> segments, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            segments.Add(BodySegment.FromBytes(bytes));
            return bytes.Length;
        }

        /// <summary>Имя в кавычках заголовка части: кавычка и переводы строки экранируются процентами.</summary>
        private static string EscapeQuoted(string value) =>
            value.Replace("\"", "%22").Replace("\r", "%0D").Replace("\n", "%0A");

        private static Exception Fail(int queryId, string message) =>
            NetworkTools.Fail(new InvalidOperationException($"Запрос №{queryId}: {message}"),
                nameof(BodyController));
    }
}
