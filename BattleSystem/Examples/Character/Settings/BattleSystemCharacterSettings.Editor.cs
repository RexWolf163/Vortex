#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character.Settings
{
    /// <summary>
    /// Редакторная часть настроек персонажей: классы для списка выбора, самопроверка (один ассет в папках
    /// <c>Resources</c>, список классов, формула роста) и её показ под полями. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemCharacterSettings : ISelfCheck
    {
        /// <summary>Что делать, если ассета настроек нет</summary>
        internal const string NoAssetProblem = "Нет ассета настроек персонажей: Resources/" + ResourcePath + ".";

        /// <summary>Что не так, если формулы роста нет</summary>
        internal const string NoFormulaProblem =
            "Формула роста не выбрана или её тип не найден (класс перенесён без [MovedFrom] или выключена сборка): " +
            "характеристики не посчитать.";

        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>
        /// Ассет настроек для редактора; <c>null</c> — ассета нет, в лог не пишет. Ничего не запоминает: ассет могли
        /// перенести, а уже загруженный Unity отдаёт без чтения с диска
        /// </summary>
        internal static BattleSystemCharacterSettings FindInEditor() =>
            Resources.Load<BattleSystemCharacterSettings>(ResourcePath);

        /// <summary>Классы для списка выбора: годные строки в порядке списка, без пустых и повторов</summary>
        internal IEnumerable<string> SelectableClasses => classes.Where((_, index) => ClassProblem(index) == null);

        /// <summary>Класс есть среди годных строк списка; регистр важен</summary>
        /// <param name="key">Ключ класса</param>
        internal bool HasClass(string key) => SelectableClasses.Contains(key, StringComparer.Ordinal);

        /// <summary>Самопроверка настроек персонажей</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);

            if (classes.Count == 0)
                issues.Add(Error(nameof(classes), "Список классов пуст: выбрать класс персонажу не из чего."));
            for (var i = 0; i < classes.Count; i++)
                if (ClassProblem(i) is { } problem)
                    issues.Add(Error($"{nameof(classes)}[{i}]", problem));

            if (HasGrowthFormula)
                issues.AddNested(nameof(growthFormula), growthFormula);
            else
                issues.Add(Error(nameof(growthFormula), NoFormulaProblem));
            return issues;
        }

        /// <summary>Чем негодна строка списка классов; <c>null</c> — годна</summary>
        private string ClassProblem(int index)
        {
            var key = classes[index];
            if (string.IsNullOrWhiteSpace(key))
                return "Пустая строка в списке классов.";
            return classes.IndexOf(key) < index ? $"Повтор класса «{key}»." : null;
        }

        /// <summary>Замечания самопроверки под полями ассета</summary>
        /// <remarks>
        /// Собираются при открытии инспектора и после изменения ассета. Второй ассет настроек, созданный при открытом
        /// инспекторе, виден при следующем открытии
        /// </remarks>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= CharacterIssueBox.Collect(this, SelfCheck);
            CharacterIssueBox.Draw(_shownIssues);
        }

        /// <summary>Забыть показанное: при следующей отрисовке собрать заново</summary>
        [OnInspectorInit]
        private void ResetShown() => _shownIssues = null;

        /// <summary>Данные ассета изменены (инспектор, отмена, загрузка)</summary>
        private void OnValidate() => ResetShown();

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
