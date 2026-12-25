#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Sdk.ItemsSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>
    /// Самопроверка ступени: предел уровня, следующая ступень, условия и цена. Круг в ступенях ищет проверка данных
    /// отряда. Данные не меняет.
    /// </summary>
    public sealed partial class HeroStage : ISelfCheck
    {
        /// <summary>Самопроверка ступени героя</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (maxLevel < 1)
                issues.Add(Error(nameof(maxLevel), $"Предел уровня {maxLevel} меньше 1."));
            if (!string.IsNullOrEmpty(nextStage))
                HeroPresetRules.Check(issues, nameof(nextStage), nextStage);
            CheckConditions(issues);
            CheckPrice(issues);
            return issues;
        }

        private void CheckConditions(List<SelfCheckIssue> issues)
        {
            for (var i = 0; i < conditions.Conditions.Count; i++)
            {
                var field = $"{nameof(conditions)}.conditions[{i}]";
                if (conditions.Conditions[i] == null)
                    issues.Add(Error(field, "Пустое условие: тип не выбран или не найден."));
                issues.AddNested(field, conditions.Conditions[i]);
            }
        }

        private void CheckPrice(List<SelfCheckIssue> issues)
        {
            var database = Database.GetDriver() as IDriverEditor;
            if (database == null && price.Length > 0)
                issues.Add(new SelfCheckIssue(nameof(price), SelfCheckIssueKind.NoContext,
                    "База данных в редакторе недоступна — предметы цены не проверены."));

            for (var i = 0; i < price.Length; i++)
            {
                var field = $"{nameof(price)}[{i}]";
                if (string.IsNullOrEmpty(price[i].ItemGuid))
                    issues.Add(Error(field, "Предмет цены не выбран."));
                else if (database != null && database.GetPresetForRecord(price[i].ItemGuid) is not ItemPreset)
                    issues.Add(Error(field, $"Предмета с GUID {price[i].ItemGuid} нет в базе."));
                if (price[i].Count < 1)
                    issues.Add(Error(field, $"Количество {price[i].Count} меньше 1."));
            }
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
