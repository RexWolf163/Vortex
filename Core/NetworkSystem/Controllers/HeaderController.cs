using System;
using System.Collections.Generic;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Заголовки попытки: слияние «по умолчанию → запрос → авторизация» и проверки — управляющие символы,
    /// неустанавливаемые заголовки, <c>Content-Type</c> при теле со своим типом.
    /// </summary>
    internal static class HeaderController
    {
        private const string ContentTypeName = "Content-Type";

        /// <summary>
        /// Заголовки одной попытки. При совпадении имён (без учёта регистра) побеждает позднейший источник:
        /// по умолчанию, затем запрос, затем тип тела, затем авторизация.
        /// </summary>
        /// <param name="defaults">Заголовки по умолчанию из настроек связи.</param>
        /// <param name="query">Дополнительные заголовки запроса.</param>
        /// <param name="contentType"><c>Content-Type</c> тела. <c>null</c> — тела нет.</param>
        /// <param name="auth">Заголовки авторизации. <c>null</c> — запрос без авторизации.</param>
        internal static Dictionary<string, string> Merge(IEnumerable<KeyValuePair<string, string>> defaults,
            IEnumerable<KeyValuePair<string, string>> query, string contentType,
            IEnumerable<KeyValuePair<string, string>> auth)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var header in defaults)
                headers[header.Key] = header.Value;
            foreach (var header in query)
                headers[header.Key] = header.Value;
            if (contentType != null)
                headers[ContentTypeName] = contentType;
            if (auth != null)
                foreach (var header in auth)
                    headers[header.Key] = header.Value;
            return headers;
        }

        /// <summary>
        /// Проверить заголовки: управляющие символы в имени или значении, неустанавливаемые заголовки
        /// транспорта, <c>Content-Type</c> при теле со своим типом. Нарушение — fast-fail.
        /// </summary>
        /// <param name="queryId">Номер запроса для сообщения об ошибке.</param>
        /// <param name="headers">Проверяемые заголовки.</param>
        /// <param name="forbidden">Заголовки, которые транспорт не даёт установить.</param>
        /// <param name="bodyDefinesContentType">У запроса есть тело: оно задаёт свой <c>Content-Type</c>.</param>
        internal static void Check(int queryId, IEnumerable<KeyValuePair<string, string>> headers,
            IReadOnlyCollection<string> forbidden, bool bodyDefinesContentType)
        {
            foreach (var header in headers)
            {
                if (HasControl(header.Key) || HasControl(header.Value))
                    throw Fail(queryId, "управляющий символ в имени или значении заголовка.");
                foreach (var name in forbidden)
                    if (string.Equals(name, header.Key, StringComparison.OrdinalIgnoreCase))
                        throw Fail(queryId, $"заголовок «{header.Key}» транспорт установить не даёт.");
                if (bodyDefinesContentType
                    && string.Equals(header.Key, ContentTypeName, StringComparison.OrdinalIgnoreCase))
                    throw Fail(queryId, "заголовок Content-Type задан вместе с телом, которое задаёт свой тип.");
            }
        }

        /// <summary>Есть ли в тексте управляющий символ.</summary>
        internal static bool HasControl(string text)
        {
            foreach (var symbol in text)
                if (char.IsControl(symbol))
                    return true;
            return false;
        }

        private static Exception Fail(int queryId, string message) =>
            NetworkTools.Fail(new InvalidOperationException($"Запрос №{queryId}: {message}"),
                nameof(HeaderController));
    }
}
