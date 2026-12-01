#if UNITY_EDITOR
using System.Collections.Generic;

namespace Vortex.Unity.DataTestsSystem.SelfCheck
{
    /// <summary>
    /// Сбор замечаний вложенных объектов: простой сериализуемый класс (например, элемент
    /// <c>[SerializeReference]</c>) реализует <see cref="ISelfCheck"/>, владелец добавляет его замечания к своим.
    /// </summary>
    public static class SelfCheckNesting
    {
        /// <summary>
        /// Добавить замечания <paramref name="nested"/>, если он реализует <see cref="ISelfCheck"/>; иначе ничего.
        /// Поле замечания получает префикс — путь вложенного объекта у владельца.
        /// </summary>
        /// <param name="issues">Замечания владельца.</param>
        /// <param name="fieldPath">Путь вложенного объекта у владельца, например <c>logic[2]</c>.</param>
        /// <param name="nested">Вложенный объект; <c>null</c> пропускается.</param>
        public static void AddNested(this List<SelfCheckIssue> issues, string fieldPath, object nested)
        {
            if (nested is not ISelfCheck check)
                return;

            foreach (var issue in check.SelfCheck())
                issues.Add(new SelfCheckIssue(
                    string.IsNullOrEmpty(issue.Field) ? fieldPath : $"{fieldPath}.{issue.Field}",
                    issue.Kind, issue.Message));
        }
    }
}
#endif
