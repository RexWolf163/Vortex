#if UNITY_EDITOR
using System;

namespace Vortex.Unity.DataTestsSystem.SelfCheck
{
    /// <summary>
    /// Замечание самопроверки: поле, вид и сообщение.
    /// </summary>
    public sealed class SelfCheckIssue
    {
        /// <summary>
        /// Путь к полю внутри объекта (например, <c>whitelists[0].tracks[4]</c>); пусто — объект целиком.
        /// Входит в ключ подтверждённого отклонения: разные значения стоит адресовать разными путями.
        /// </summary>
        public string Field { get; }

        /// <summary>Вид замечания.</summary>
        public SelfCheckIssueKind Kind { get; }

        /// <summary>Сообщение для отчёта.</summary>
        public string Message { get; }

        public SelfCheckIssue(string field, SelfCheckIssueKind kind, string message)
        {
            if (string.IsNullOrEmpty(message))
                throw new ArgumentException("Сообщение замечания не задано.", nameof(message));

            Field = field ?? string.Empty;
            Kind = kind;
            Message = message;
        }
    }
}
#endif
