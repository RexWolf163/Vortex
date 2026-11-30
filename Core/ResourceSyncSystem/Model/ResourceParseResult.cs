using System;

namespace Vortex.Core.ResourceSyncSystem.Model
{
    /// <summary>
    /// Вердикт провайдера по одному завершённому запросу: строка-кандидат в кэш (может быть пустой) либо
    /// непустой текст отказа — ровно одно из двух.
    /// </summary>
    /// <remarks>
    /// Удача — <see cref="Value"/> не <c>null</c>; пустая строка — тоже удача. Проверку предела длины и запись
    /// в кэш делает пакет, а не провайдер. Создаётся только фабриками; нарушение их условий — fast-fail.
    /// </remarks>
    public sealed class ResourceParseResult
    {
        /// <summary>Строка для кэша при удаче; <c>null</c> — отказ.</summary>
        public string Value { get; }

        /// <summary>Текст отказа; <c>null</c> — удача.</summary>
        public string Error { get; }

        private ResourceParseResult(string value, string error)
        {
            Value = value;
            Error = error;
        }

        /// <summary>Удача: строка для кэша.</summary>
        /// <param name="value">Строка для кэша; пустая допустима, <c>null</c> — fast-fail.</param>
        public static ResourceParseResult Success(string value)
        {
            if (value == null)
                throw ResourceSyncTools.Fail(new ArgumentNullException(nameof(value),
                    "Удача разбора без строки: для отказа — Failed с текстом."), nameof(ResourceParseResult));
            return new ResourceParseResult(value, null);
        }

        /// <summary>Отказ: текст причины.</summary>
        /// <param name="error">Текст причины; пустой или <c>null</c> — fast-fail.</param>
        public static ResourceParseResult Failed(string error)
        {
            if (string.IsNullOrEmpty(error))
                throw ResourceSyncTools.Fail(new ArgumentException(
                    "Отказ разбора без текста причины.", nameof(error)), nameof(ResourceParseResult));
            return new ResourceParseResult(null, error);
        }
    }
}
