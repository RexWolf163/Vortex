#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Sdk.ItemsSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.PlayerInventory.Settings
{
    /// <summary>
    /// Редакторная часть настроек инвентаря игрока: самопроверка для Data Tests — один ассет в папках
    /// <c>Resources</c>, заполненные ограничения, предметы стартового наполнения. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemPlayerInventorySettings : ISelfCheck
    {
        private const string VerifiersPath = nameof(template) + ".verifiers";
        private const string FillPath = nameof(template) + ".startupFill";

        /// <summary>Самопроверка настроек инвентаря игрока</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);

            for (var i = 0; i < template.Verifiers.Count; i++)
                if (template.Verifiers[i] == null)
                    issues.Add(Error($"{VerifiersPath}[{i}]", "Пустое ограничение: слот не заполнен или тип не найден."));

            AddFillIssues(issues);
            return issues;
        }

        /// <summary>
        /// Строки стартового наполнения. Инвентарь их не открывает, поэтому они читаются как поля ассета
        /// </summary>
        private void AddFillIssues(List<SelfCheckIssue> issues)
        {
            using var asset = new SerializedObject(this);
            var fill = asset.FindProperty(FillPath);
            if (fill.arraySize == 0)
                return;

            if (Database.GetDriver() is not IDriverEditor database)
            {
                issues.Add(new SelfCheckIssue(FillPath, SelfCheckIssueKind.NoContext,
                    "База данных в редакторе недоступна — предметы стартового наполнения не проверены."));
                return;
            }

            for (var i = 0; i < fill.arraySize; i++)
            {
                var guid = fill.GetArrayElementAtIndex(i).FindPropertyRelative("presetGuid").stringValue;
                if (string.IsNullOrEmpty(guid))
                    issues.Add(Error($"{FillPath}[{i}]", "Предмет не выбран."));
                else if (database.GetPresetForRecord(guid) is not ItemPreset)
                    issues.Add(Error($"{FillPath}[{i}]", $"Предмета с GUID {guid} нет в базе."));
            }
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
