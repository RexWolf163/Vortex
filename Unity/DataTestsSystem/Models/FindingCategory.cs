using System;

namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Класс результата, который объявляет проверка (например, «OK», «Не адрессабл», «Потерян»).
    /// Находки ссылаются на категорию по <see cref="Id"/> в пределах одного отчёта.
    /// </summary>
    public sealed class FindingCategory
    {
        /// <summary>Идентификатор категории, уникальный в пределах проверки.</summary>
        public string Id { get; }

        /// <summary>Название для окна отчёта.</summary>
        public string Title { get; }

        /// <summary>Тяжесть: по ней находка попадает в «норма / предупреждения / ошибки».</summary>
        public FindingSeverity Severity { get; }

        public FindingCategory(string id, string title, FindingSeverity severity)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Id категории не задан.", nameof(id));
            if (string.IsNullOrEmpty(title))
                throw new ArgumentException($"Название категории «{id}» не задано.", nameof(title));

            Id = id;
            Title = title;
            Severity = severity;
        }
    }
}
