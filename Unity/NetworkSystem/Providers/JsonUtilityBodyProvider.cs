using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Body;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Unity.NetworkSystem.Providers
{
    /// <summary>
    /// Провайдер тела на <see cref="JsonUtility"/>: объект → JSON в UTF-8, байты → объект, плоская раскладка
    /// по сериализуемым полям верхнего уровня. Провайдер по умолчанию в новом ассете настроек связи.
    /// </summary>
    /// <remarks>
    /// Правила те же, что у сериализации Unity: видны открытые поля и закрытые с <c>[SerializeField]</c>,
    /// кроме полей только для чтения; свойства и словари не поддерживаются. Плоская раскладка берёт ещё
    /// поля <c>DateTime</c> и <c>decimal</c>, которые в JSON JsonUtility не пишет. Корень — только объект:
    /// коллекцию, строку, число, <c>bool</c> и enum JsonUtility молча превращает в «{}», поэтому они —
    /// ошибка программиста.
    /// </remarks>
    [Serializable]
    public sealed class JsonUtilityBodyProvider : BodyProvider
    {
        private const string ContentType = "application/json; charset=utf-8";

        /// <inheritdoc/>
        public override BytesBody Serialize(object value)
        {
            var problem = FindRootProblem(value);
            if (problem != null)
                throw new InvalidOperationException(problem);
            return new BytesBody(Encoding.UTF8.GetBytes(JsonUtility.ToJson(value)), ContentType);
        }

        /// <inheritdoc/>
        public override ReadResult<T> Deserialize<T>(byte[] bytes)
        {
            try
            {
                var value = JsonUtility.FromJson<T>(DecodeText(bytes));
                return value == null
                    ? ReadResult<T>.Failed($"JsonUtility не собрал объект класса {typeof(T).Name}.")
                    : ReadResult<T>.Success(value);
            }
            catch (Exception exception)
            {
                return ReadResult<T>.Failed($"JsonUtility не разобрал тело в {typeof(T).Name}: {exception.Message}");
            }
        }

        /// <inheritdoc/>
        public override bool CanFlatten => true;

        /// <inheritdoc/>
        public override IReadOnlyList<KeyValuePair<string, object>> Flatten(object value)
        {
            var problem = FindRootProblem(value);
            if (problem != null)
            {
                Debug.LogError(problem);
                throw new InvalidOperationException(problem);
            }

            var parameters = new List<KeyValuePair<string, object>>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;
            for (var type = value.GetType(); type != null && type != typeof(object); type = type.BaseType)
                foreach (var field in type.GetFields(flags))
                {
                    // Те же поля, что сериализует Unity: поле только для чтения он пропускает
                    if (field.IsNotSerialized || field.IsInitOnly
                                              || (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false)))
                        continue;
                    if (!IsFlat(field.FieldType))
                    {
                        var message = $"Поле «{field.Name}» типа {field.FieldType.Name}: вложенный объект или " +
                                      "коллекция в параметры адреса не раскладываются.";
                        Debug.LogError(message);
                        throw new InvalidOperationException(message);
                    }

                    // Пустая строка вместо null — так же сериализует строки сам JsonUtility
                    parameters.Add(new KeyValuePair<string, object>(field.Name, field.GetValue(value) ?? string.Empty));
                }

            return parameters;
        }

        /// <summary>Текст тела в UTF-8; метка порядка байт (BOM) в начале пропускается.</summary>
        private static string DecodeText(byte[] bytes)
        {
            var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
        }

        /// <summary>
        /// Почему значение не годится в корень: коллекция, строка, число, <c>bool</c> или enum.
        /// <c>null</c> — корень годится.
        /// </summary>
        private static string FindRootProblem(object value)
        {
            var type = value.GetType();
            return type.IsPrimitive || type.IsEnum || type == typeof(decimal) || value is IEnumerable
                ? $"JsonUtility не сериализует {type.Name} как корень: нужен объект с сериализуемыми полями."
                : null;
        }

        /// <summary>Тип значения параметра адреса: строка, целое, дробное, <c>bool</c>, дата, enum.</summary>
        private static bool IsFlat(Type type) =>
            type == typeof(string) || type == typeof(bool) || type.IsEnum
            || type == typeof(sbyte) || type == typeof(byte) || type == typeof(short) || type == typeof(ushort)
            || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong)
            || type == typeof(float) || type == typeof(double) || type == typeof(decimal)
            || type == typeof(DateTime);
    }
}
