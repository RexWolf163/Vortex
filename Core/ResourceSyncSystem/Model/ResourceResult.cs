using System;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.ResourceSyncSystem.Model
{
    /// <summary>
    /// Итог одного запуска провайдера для подписчиков: ключ, аргумент запуска, запрос сетевого ядра (если он
    /// отправлялся) и ровно одно из двух — значение, уже записанное в кэш в памяти, либо текст неудачи от
    /// пакета или провайдера.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Удача — <see cref="Value"/> не <c>null</c>; пустая строка — тоже удача. Сетевой итог (исход, код,
    /// сообщение) отдельно не перечисляется: он в <see cref="Query"/>.
    /// </para>
    /// <para>
    /// Неизменяемость неглубокая: <see cref="Query"/> — объект сетевого ядра, не копия. Запрос уже изъят из
    /// реестра ядра: подписчик его только читает — не отправляет и не освобождает.
    /// </para>
    /// <para>Создаётся только пакетом, фабриками; нарушение их условий — fast-fail.</para>
    /// </remarks>
    public sealed class ResourceResult
    {
        /// <summary>Ключ провайдера, чей это итог.</summary>
        public string Key { get; }

        /// <summary>Аргумент запуска; <c>null</c> — запуск при старте приложения.</summary>
        public string Data { get; }

        /// <summary>Завершённый запрос, изъятый из реестра ядра; <c>null</c> — запрос не отправлялся.</summary>
        public Query Query { get; }

        /// <summary>Строка при удаче (может быть пустой), уже записанная в кэш в памяти; <c>null</c> — неудача.</summary>
        public string Value { get; }

        /// <summary>Текст неудачи от пакета или провайдера; <c>null</c> — удача.</summary>
        public string Error { get; }

        private ResourceResult(string key, string data, Query query, string value, string error)
        {
            if (string.IsNullOrEmpty(key))
                throw ResourceSyncTools.Fail(new ArgumentException("Итог запуска без ключа провайдера.", nameof(key)),
                    nameof(ResourceResult));

            Key = key;
            Data = data;
            Query = query;
            Value = value;
            Error = error;
        }

        /// <summary>
        /// Неудача без отправки: пакет не готов или выключен, сеть не готова, исключение при сборке запроса
        /// провайдером или исключение ядра при запуске (например, неизвестный хост).
        /// </summary>
        /// <param name="key">Ключ провайдера; пустой — fast-fail.</param>
        /// <param name="data">Аргумент запуска.</param>
        /// <param name="error">Текст неудачи; пустой — fast-fail.</param>
        internal static ResourceResult NotSent(string key, string data, string error)
        {
            RequireError(error);
            return new ResourceResult(key, data, null, null, error);
        }

        /// <summary>Удача: строка провайдера прошла предел и записана в кэш в памяти.</summary>
        /// <param name="key">Ключ провайдера; пустой — fast-fail.</param>
        /// <param name="data">Аргумент запуска.</param>
        /// <param name="query">Завершённый запрос; <c>null</c> — fast-fail.</param>
        /// <param name="value">Строка; <c>null</c> — fast-fail, пустая допустима.</param>
        internal static ResourceResult Success(string key, string data, Query query, string value)
        {
            RequireQuery(query);
            if (value == null)
                throw ResourceSyncTools.Fail(new ArgumentNullException(nameof(value),
                    "Удача запуска без строки: для неудачи — Failed с текстом."), nameof(ResourceResult));
            return new ResourceResult(key, data, query, value, null);
        }

        /// <summary>
        /// Неудача после отправки: отказ разбора, превышение предела длины или исключение провайдера при разборе.
        /// </summary>
        /// <param name="key">Ключ провайдера; пустой — fast-fail.</param>
        /// <param name="data">Аргумент запуска.</param>
        /// <param name="query">Завершённый запрос; <c>null</c> — fast-fail (неотправленный — NotSent).</param>
        /// <param name="error">Текст неудачи; пустой — fast-fail.</param>
        internal static ResourceResult Failed(string key, string data, Query query, string error)
        {
            RequireQuery(query);
            RequireError(error);
            return new ResourceResult(key, data, query, null, error);
        }

        private static void RequireQuery(Query query)
        {
            if (query == null)
                throw ResourceSyncTools.Fail(new ArgumentNullException(nameof(query),
                    "Итог после отправки без запроса: для неотправленного — NotSent."), nameof(ResourceResult));
        }

        private static void RequireError(string error)
        {
            if (string.IsNullOrEmpty(error))
                throw ResourceSyncTools.Fail(new ArgumentException("Неудача без текста причины.", nameof(error)),
                    nameof(ResourceResult));
        }
    }
}
