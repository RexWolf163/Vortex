using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Body;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Unity.NetworkSystem.Providers
{
    /// <summary>
    /// Провайдер тела на Newtonsoft Json: объект → JSON в UTF-8, байты → объект, плоская раскладка
    /// по свойствам верхнего уровня. Сборка собирается, только если пакет Newtonsoft установлен.
    /// </summary>
    /// <remarks>
    /// Работает на собственных настройках сериализации: общие настройки проекта
    /// (<c>JsonConvert.DefaultSettings</c>) на него не влияют.
    /// </remarks>
    [Serializable]
    public sealed class NewtonsoftBodyProvider : BodyProvider
    {
        private const string ContentType = "application/json; charset=utf-8";

        /// <summary>Сериализатор тел: настройки библиотеки по умолчанию, лишний текст после JSON — ошибка.</summary>
        private static readonly JsonSerializer Serializer =
            JsonSerializer.Create(new JsonSerializerSettings { CheckAdditionalContent = true });

        /// <summary>Сериализатор плоской раскладки: enum — по имени, как у параметров адреса.</summary>
        private static readonly JsonSerializer FlattenSerializer = JsonSerializer.Create(
            new JsonSerializerSettings { Converters = { new StringEnumConverter() } });

        /// <inheritdoc/>
        public override BytesBody Serialize(object value)
        {
            using var writer = new StringWriter(CultureInfo.InvariantCulture);
            Serializer.Serialize(writer, value);
            return new BytesBody(Encoding.UTF8.GetBytes(writer.ToString()), ContentType);
        }

        /// <inheritdoc/>
        public override ReadResult<T> Deserialize<T>(byte[] bytes)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(DecodeText(bytes)));
                var value = Serializer.Deserialize<T>(reader);
                return value == null
                    ? ReadResult<T>.Failed($"Newtonsoft не собрал объект класса {typeof(T).Name}: в теле null.")
                    : ReadResult<T>.Success(value);
            }
            catch (Exception exception)
            {
                // Исход чтения — в результате: конструктор или конвертер класса бросает не только JsonException
                return ReadResult<T>.Failed($"Newtonsoft не разобрал тело в {typeof(T).Name}: {exception.Message}");
            }
        }

        /// <summary>Текст тела в UTF-8; метка порядка байт (BOM) в начале пропускается.</summary>
        private static string DecodeText(byte[] bytes)
        {
            var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
        }

        /// <inheritdoc/>
        public override bool CanFlatten => true;

        /// <inheritdoc/>
        public override IReadOnlyList<KeyValuePair<string, object>> Flatten(object value)
        {
            var parameters = new List<KeyValuePair<string, object>>();
            foreach (var property in JObject.FromObject(value, FlattenSerializer).Properties())
            {
                if (property.Value is not JValue scalar)
                {
                    var message = $"Свойство «{property.Name}»: вложенный объект или коллекция в параметры " +
                                  "адреса не раскладываются.";
                    Debug.LogError(message);
                    throw new InvalidOperationException(message);
                }

                parameters.Add(new KeyValuePair<string, object>(property.Name, scalar.Value ?? string.Empty));
            }

            return parameters;
        }
    }
}
