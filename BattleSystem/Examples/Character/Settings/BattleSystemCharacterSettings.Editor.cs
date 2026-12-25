#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character.Settings
{
    /// <summary>
    /// Редакторная часть настроек персонажей: классы для списка выбора, самопроверка (один ассет в папках
    /// <c>Resources</c>, список классов, формула роста, коэффициент здоровья, врождённые черты, стартовые баффы) и её
    /// показ под полями. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemCharacterSettings : ISelfCheck
    {
        /// <summary>Что не так, если формулы роста нет</summary>
        internal const string NoFormulaProblem =
            "Формула роста не выбрана или её тип не найден (класс перенесён без [MovedFrom] или выключена сборка): " +
            "характеристики не посчитать.";

        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>Ассет настроек для редактора; <c>null</c> — ассета нет или их несколько, в лог не пишет</summary>
        /// <param name="problem">Почему ассета нет; найден — <c>null</c></param>
        internal static BattleSystemCharacterSettings FindInEditor(out string problem) =>
            SettingsAssetFinder.Find<BattleSystemCharacterSettings>(out problem);

        /// <summary>
        /// Пункты списка классов для инспекторов: годные строки настроек; нет ассета настроек — пусто, об этом скажет
        /// самопроверка
        /// </summary>
        public static IEnumerable<string> GetClassOptions()
        {
            var settings = FindInEditor(out _);
            return settings == null ? Array.Empty<string>() : settings.SelectableClasses;
        }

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
            if (!HasValidHealthCoefficient)
                issues.Add(Error(nameof(healthCoefficient),
                    $"Коэффициент здоровья — {healthCoefficient}, нужно не меньше {MinHealthCoefficient}."));

            for (var i = 0; i < innateTraits.Count; i++)
                if (InnateTraitProblem(i) is { } problem)
                    issues.Add(Error($"{nameof(innateTraits)}[{i}]", problem));
            for (var i = 0; i < startBuffs.Count; i++)
                if (StartBuffProblem(i) is { } problem)
                    issues.Add(Error($"{nameof(startBuffs)}[{i}]", problem));
            return issues;
        }

        /// <summary>Чем негодна строка списка врождённых черт; <c>null</c> — годна</summary>
        /// <remarks>Ищет в базе, загруженной в память: только что созданной черты в ней может ещё не быть</remarks>
        private string InnateTraitProblem(int index)
        {
            var guid = innateTraits[index];
            if (string.IsNullOrEmpty(guid))
                return "Врождённая черта не выбрана.";
            if (innateTraits.IndexOf(guid) < index)
                return "Повтор врождённой черты: её действие удвоится.";
            return Database.GetRecords<InnateTraitDefinition>().Any(trait => trait.GuidPreset == guid)
                ? null
                : $"Врождённой черты «{guid}» в Database нет. Запись удалена, это не врождённая черта или она не " +
                  "одиночная; только что созданную база в памяти может ещё не видеть.";
        }

        /// <summary>Чем негодна строка списка стартовых баффов; <c>null</c> — годна</summary>
        /// <remarks>Ищет в базе, загруженной в память: только что созданного баффа в ней может ещё не быть</remarks>
        private string StartBuffProblem(int index)
        {
            var guid = startBuffs[index];
            if (string.IsNullOrEmpty(guid))
                return "Стартовый бафф не выбран.";
            if (startBuffs.IndexOf(guid) < index)
                return "Повтор стартового баффа.";
            return Database.GetRecords<BuffDefinition>().Any(buff => buff.GuidPreset == guid)
                ? null
                : $"Баффа «{guid}» в Database нет. Запись удалена, это не бафф или он не одиночный; только что " +
                  "созданный база в памяти может ещё не видеть.";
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
