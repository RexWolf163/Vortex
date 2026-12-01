#if UNITY_EDITOR
using System.Collections.Generic;

namespace Vortex.Unity.DataTestsSystem.SelfCheck
{
    /// <summary>
    /// Самопроверка данных объекта для проверки «Self Checks» (<c>Tools/Vortex/Tests/Self Checks</c>).
    /// Реализуют MonoBehaviour и ScriptableObject: проверка находит экземпляры в префабах, ассетах и открытых
    /// сценах и собирает их ответы в общий отчёт. Простые сериализуемые классы корнями обхода не являются —
    /// их проверяет владелец.
    /// </summary>
    /// <remarks>
    /// Контракт существует только в редакторе: в реализующем классе интерфейс подключается под
    /// <c>#if UNITY_EDITOR</c> вместе с методом.
    /// <list type="bullet">
    /// <item>Только чтение: данные, ассеты и сцены не меняются.</item>
    /// <item>Контекст (связанные ассеты, объекты сцены) реализация собирает сама. Если для проверки не хватает
    /// данных — возвращает <see cref="SelfCheckIssueKind.NoContext"/> с пояснением, а не «норму».</item>
    /// <item>Исключение не обрывает обход: оно становится находкой-ошибкой.</item>
    /// <item>Один и тот же метод удобно вызывать и из валидатора инспектора — источник проверки один.</item>
    /// </list>
    /// </remarks>
    public interface ISelfCheck
    {
        /// <summary>
        /// Проверить свои данные. Пустой список — проверка пройдена.
        /// </summary>
        IReadOnlyList<SelfCheckIssue> SelfCheck();
    }
}
#endif
