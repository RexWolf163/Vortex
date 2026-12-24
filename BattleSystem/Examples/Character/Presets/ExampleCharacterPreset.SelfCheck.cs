#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Самопроверка пресета персонажа: одиночная запись, класс из списка настроек, перенос в рабочую копию, рост
    /// характеристик, способности и расширения.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Есть ли класс в списке, отвечают настройки; чем негоден рост — правила роста. Здесь эти правила не
    /// повторяются.</item>
    /// <item>Способность, указанная дважды, — не ошибка: в списке открытых она стоит дважды.</item>
    /// <item>Что в обычной атаке ровно один удар обычной атаки, проверяет раздел Data Tests: пакет персонажа не знает
    /// логик способностей.</item>
    /// <item>Есть ли способность, судит база, загруженная в память. Пока её не перечитали, удалённая способность
    /// замечания не даёт, а только что созданная даёт ложное. Сама проверка базу не перечитывает: загрузка полная, а
    /// проверка идёт по каждому пресету.</item>
    /// </list>
    /// </remarks>
    public sealed partial class ExampleCharacterPreset : ISelfCheck
    {
        private const string BasicAttackField = nameof(composition) + ".basicAttack";
        private const string ExtraAbilitiesField = nameof(composition) + ".extraAbilities";
        private const string ExtensionsField = nameof(composition) + ".extensions";

        /// <summary>Самопроверка пресета персонажа</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => Check((ExampleCharacterDefinition)GetData());

        /// <summary>Замечания по пресету и его рабочей копии</summary>
        /// <param name="record">Рабочая копия текущих данных пресета</param>
        private IReadOnlyList<SelfCheckIssue> Check(ExampleCharacterDefinition record)
        {
            var issues = new List<SelfCheckIssue>();
            if (type != RecordTypes.Singleton)
                issues.Add(Error(nameof(type), "Персонаж — только одиночная запись (Singleton)."));
            CheckClass(issues);
            CheckTransfer(issues, record);

            // Состава в копии нет — читать рост неоткуда, о причине уже сказано
            if (record.Composition != null)
                foreach (var (key, field, title) in CharacteristicRows.All)
                    CharacterGrowthRules.Check(issues, field, title, key,
                        ExampleCharacterController.GetGrowth(record, key));

            CheckAbilities(issues);
            CheckExtensions(issues);
            return issues;
        }

        private void CheckClass(List<SelfCheckIssue> issues)
        {
            var settings = BattleSystemCharacterSettings.FindInEditor();
            if (settings == null)
                issues.Add(new SelfCheckIssue(nameof(classKey), SelfCheckIssueKind.NoContext,
                    BattleSystemCharacterSettings.NoAssetProblem));
            else if (string.IsNullOrEmpty(classKey))
                issues.Add(Error(nameof(classKey), "Класс не выбран."));
            else if (!settings.HasClass(classKey))
                issues.Add(Error(nameof(classKey),
                    $"Класса «{classKey}» нет в списке настроек персонажей: выберите класс заново."));
        }

        /// <summary>Перенос в рабочую копию: класс, обычная атака, число способностей и расширений те же</summary>
        private void CheckTransfer(List<SelfCheckIssue> issues, ExampleCharacterDefinition record)
        {
            const string lost = "потеряно при переносе в рабочую копию — причина в логе.";
            if (record.ClassKey != classKey)
                issues.Add(Error(nameof(classKey), $"Класс: {lost}"));

            var copy = record.Composition;
            if (copy == null)
            {
                issues.Add(Error(nameof(composition), $"Состав: {lost}"));
                return;
            }

            if (copy.BasicAttack != composition.BasicAttack)
                issues.Add(Error(BasicAttackField, $"Обычная атака: {lost}"));
            if (copy.ExtraAbilities.Count != composition.ExtraAbilities.Count)
                issues.Add(Error(ExtraAbilitiesField, $"Способности: {lost}"));
            if (copy.Extensions.Count != composition.Extensions.Count)
                issues.Add(Error(ExtensionsField, $"Расширения: {lost}"));
        }

        private void CheckAbilities(List<SelfCheckIssue> issues)
        {
            CheckAbility(issues, BasicAttackField, "Обычная атака", composition.BasicAttack);
            for (var i = 0; i < composition.ExtraAbilities.Count; i++)
            {
                var ability = composition.ExtraAbilities[i];
                CheckAbility(issues, $"{ExtraAbilitiesField}[{i}].abilityGuid", "Способность", ability.AbilityGuid);
                if (ability.OpenLevel < ExampleCharacterController.MinLevel)
                    issues.Add(Error($"{ExtraAbilitiesField}[{i}].openLevel",
                        $"Уровень открытия — {ability.OpenLevel}, нужно не меньше " +
                        $"{ExampleCharacterController.MinLevel}."));
            }
        }

        private static void CheckAbility(List<SelfCheckIssue> issues, string field, string title, string guid)
        {
            if (string.IsNullOrEmpty(guid))
                issues.Add(Error(field, $"{title}: не задана."));
            else if (FindAbility(guid) == null)
                issues.Add(Error(field,
                    $"{title}: способности «{guid}» в Database нет. Запись удалена, это не способность или она не " +
                    "одиночная; только что созданную база в памяти может ещё не видеть."));
        }

        private void CheckExtensions(List<SelfCheckIssue> issues)
        {
            var types = new HashSet<Type>();
            for (var i = 0; i < composition.Extensions.Count; i++)
            {
                var field = $"{ExtensionsField}[{i}]";
                var extension = composition.Extensions[i];
                if (extension == null)
                {
                    issues.Add(Error(field,
                        "Пустой элемент или тип расширения не найден (класс перенесён без [MovedFrom] или выключена " +
                        "сборка)."));
                    continue;
                }

                var extensionType = extension.GetType();
                if (!types.Add(extensionType))
                    issues.Add(Error(field,
                        $"Повтор типа расширения {extensionType.Name}: по типу отдаётся только первое."));
                CharacterTypeForm.Check(issues, field, extensionType);
                issues.AddNested(field, extension);
            }
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
