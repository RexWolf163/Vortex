using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.CombatMath.Settings;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Типы урона в пресетах черт: каждый выбранный тип есть в настройках «Математика боя», где бы он ни лежал — в логике,
    /// в списке или во вложенном объекте.
    /// </summary>
    /// <remarks>
    /// Годен ли тип, решает его собственная самопроверка. Проверка ловит и владельца, который забыл включить её в свою.
    /// «Не определён» — не находка. Без настроек не судит и «OK» не ставит: об их отсутствии сообщает
    /// <see cref="CombatMathSettingsCheck"/>.
    /// </remarks>
    internal sealed class DamageTypeCheck : IBattleCheckPart
    {
        private static readonly FindingCategory Lost = new("lost-damage-type", "Типа урона нет в настройках",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { Lost };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (CombatMathEditorSettings.Find().State != CombatMathEditorSettings.SearchState.Ready)
                return;

            var paths = run.FindPresets(PresetFiles.FindTraitPresetTypes());
            foreach (var (path, preset) in run.Load<ScriptableObject>(paths))
                CheckPreset(run, preset, path);
        }

        /// <summary>Находки одного пресета; потерянных типов нет — одна «OK»</summary>
        private static void CheckPreset(BattleCheckRun run, ScriptableObject preset, string path)
        {
            var owner = $"{preset.GetType().Name} «{preset.name}»";
            var count = run.Findings.Count;
            using var serialized = new SerializedObject(preset);
            foreach (var (property, type) in FindDamageTypes(serialized))
            foreach (var issue in type.SelfCheck())
                if (issue.Kind == SelfCheckIssueKind.Error)
                    // Текст входит в ключ находки: иначе подтверждённый тип скрыл бы другой потерянный тип того же поля
                    run.Add(new FindingLocation(path, 0, owner, property, $"{owner}|{issue.Message}"), preset.name,
                        Lost, issue.Message);

            if (run.Findings.Count == count)
                run.Add(new FindingLocation(path, 0, owner, string.Empty), preset.name, BattleCheckRun.Ok);
        }

        /// <summary>
        /// Все типы урона среди сериализованных полей, с путём поля. В объект по ссылке входит один раз: так обход
        /// кончается и при ссылке по кругу, а общий объект не даёт повторов
        /// </summary>
        /// <param name="preset">Пресет</param>
        private static IEnumerable<(string Path, DamageType Type)> FindDamageTypes(SerializedObject preset)
        {
            var visited = new HashSet<long>();
            var property = preset.GetIterator();
            var enter = true;
            while (property.Next(enter))
            {
                // Имя типа сверяется до чтения значения: значение дорогое и есть не у каждого поля
                if (property.propertyType == SerializedPropertyType.Generic && property.type == nameof(DamageType) &&
                    property.boxedValue is DamageType type)
                {
                    enter = false;
                    yield return (property.propertyPath, type);
                    continue;
                }

                enter = property.propertyType switch
                {
                    SerializedPropertyType.ManagedReference =>
                        property.managedReferenceValue != null && visited.Add(property.managedReferenceId),
                    SerializedPropertyType.Generic => true,
                    _ => false
                };
            }
        }
    }
}
