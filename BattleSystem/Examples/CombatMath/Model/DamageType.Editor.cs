#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.CombatMath.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Редакторная часть типа урона: список выбора из настроек «Математика боя», ошибка под полем и самопроверка.
    /// Потерянный ключ сам не заменяется.
    /// </summary>
    /// <remarks>
    /// Самопроверку вызывает владелец поля: класс, в котором объявлен тип урона, добавляет её к своей через
    /// <see cref="SelfCheckNesting.AddNested"/>.
    /// </remarks>
    public sealed partial class DamageType : ISelfCheck
    {
        /// <summary>
        /// Самопроверка: выбранный тип есть в списке настроек. «Не определён» — без замечаний: допустим ли он, решает
        /// владелец поля
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var issue = IsDefined ? KeyIssue() : null;
            if (issue != null)
                issues.Add(issue);
            return issues;
        }

        /// <summary>
        /// Единственное решение о ключе — для инспектора и самопроверки: настроек нет — проверить не по чему; ключ
        /// задан, но в списке его нет — ошибка; иначе замечания нет
        /// </summary>
        private SelfCheckIssue KeyIssue()
        {
            var settings = CombatMathEditorSettings.Find();
            if (settings.State != CombatMathEditorSettings.SearchState.Ready)
                return new SelfCheckIssue(nameof(key), SelfCheckIssueKind.NoContext, settings.Problem);
            return IsDefined && !settings.Element.HasDamageType(Key)
                ? new SelfCheckIssue(nameof(key), SelfCheckIssueKind.Error,
                    $"Типа урона «{Key}» нет в списке настроек «Математика боя»: выберите тип заново.")
                : null;
        }

        // Имена трёх методов ниже заданы строкой в атрибутах поля key

        /// <summary>
        /// Пункты списка: «Не определён», затем годные типы из настроек. О пустых строках и повторах сообщает
        /// самопроверка настроек
        /// </summary>
        private IEnumerable<ValueDropdownItem<string>> KeyOptions()
        {
            yield return new ValueDropdownItem<string>("Не определён", string.Empty);

            var settings = CombatMathEditorSettings.Find();
            if (settings.State != CombatMathEditorSettings.SearchState.Ready)
                yield break;

            foreach (var type in settings.Element.SelectableDamageTypes)
                yield return new ValueDropdownItem<string>(type, type);
        }

        /// <summary>
        /// Ключ не подтверждён списком. Без настроек — всегда, даже для «Не определён»: иначе список из одного пункта
        /// выглядел бы нормой
        /// </summary>
        private bool IsKeyLost() => KeyIssue() != null;

        /// <summary>Текст ошибки под полем; пусто — ошибки нет</summary>
        private string LostKeyMessage() => KeyIssue()?.Message ?? string.Empty;
    }
}
#endif
