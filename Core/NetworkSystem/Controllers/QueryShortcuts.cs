using System.Collections.Generic;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Body;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Короткие формы цепочки сборки запроса: каждая сводится к операциям <see cref="QueryController"/> —
    /// набор параметров, набор заголовков, тело каждого вида без явного создания объекта тела.
    /// </summary>
    /// <remarks>
    /// Каждая короткая форма сначала проверяет, что запрос ещё собирается, — до разбора своих аргументов;
    /// запись в запрос выполняют основные операции.
    /// </remarks>
    public static class QueryShortcuts
    {
        /// <summary>Параметры адреса набором «имя → значение», в порядке набора.</summary>
        public static Query SetParameters(this Query query, IEnumerable<KeyValuePair<string, object>> parameters)
        {
            QueryController.RequireBuilding(query, nameof(SetParameters));
            foreach (var parameter in parameters)
                query.SetParameter(parameter.Key, parameter.Value);
            return query;
        }

        /// <summary>Дополнительные заголовки набором «имя → значение».</summary>
        public static Query SetHeaders(this Query query, IEnumerable<KeyValuePair<string, string>> headers)
        {
            QueryController.RequireBuilding(query, nameof(SetHeaders));
            foreach (var header in headers)
                query.SetHeader(header.Key, header.Value);
            return query;
        }

        /// <summary>Тело — объект: его сериализует провайдер тела при запуске.</summary>
        public static Query SetObject(this Query query, object value)
        {
            QueryController.RequireBuilding(query, nameof(SetObject));
            return query.SetBody(new ObjectBody(value));
        }

        /// <summary>Тело — готовые байты с их Content-Type.</summary>
        public static Query SetBytes(this Query query, byte[] bytes, string contentType)
        {
            QueryController.RequireBuilding(query, nameof(SetBytes));
            return query.SetBody(new BytesBody(bytes, contentType));
        }

        /// <summary>Тело — текст. Content-Type не задан — <c>text/plain; charset=utf-8</c>.</summary>
        public static Query SetText(this Query query, string text, string contentType = null)
        {
            QueryController.RequireBuilding(query, nameof(SetText));
            return query.SetBody(new TextBody(text, contentType));
        }

        /// <summary>Тело — форма: поля «имя → значение» в порядке набора.</summary>
        public static Query SetForm(this Query query, IEnumerable<KeyValuePair<string, object>> fields)
        {
            QueryController.RequireBuilding(query, nameof(SetForm));
            return query.SetBody(new FormBody(fields));
        }

        /// <summary>Тело — multipart: части в порядке набора.</summary>
        public static Query SetMultipart(this Query query, IEnumerable<MultipartPart> parts)
        {
            QueryController.RequireBuilding(query, nameof(SetMultipart));
            return query.SetBody(new MultipartBody(parts));
        }
    }
}
