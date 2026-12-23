using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Состав способностей: пресет разбирает тот же контроллер, что и бой, и каждое нарушение — отдельная находка. Кроме
    /// того, логика с полем вида цели обязана отдавать его составу, иначе правила её вида не видят.
    /// </summary>
    /// <remarks>
    /// Настройку логик по одной и роли списков проверяет самопроверка пресета; строки о настройке логики совпадают с
    /// ней — источник общий. Бафф ищется в базе записей, как в бою; перед обходом она перечитывается, а самопроверка
    /// пользуется той, что в памяти, — о баффе ответы могут разойтись. В Play Mode база не перечитывается, об этом
    /// отдельная находка.
    /// </remarks>
    internal sealed class AbilityCompositionCheck : IBattleCheckPart
    {
        private static readonly FindingCategory Violation = new("violation", "Способность собрана неверно",
            FindingSeverity.Error);

        private static readonly FindingCategory HiddenKind = new("hidden-target-kind",
            "Состав не видит вида цели логики", FindingSeverity.Error);

        private static readonly FindingCategory StaleDatabase = new("stale-database", "База записей не перечитана",
            FindingSeverity.Warning);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { Violation, HiddenKind, StaleDatabase };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            var paths = run.FindPresets(typeof(AbilityPreset));
            if (paths.Count > 0)
                RefreshDatabase(run);
            foreach (var (path, preset) in run.Load<AbilityPreset>(paths))
                CheckAbility(run, preset, path);
        }

        /// <summary>
        /// Перечитать базу записей: та, что в памяти, не замечает новых и удалённых пресетов баффов. В Play Mode драйвер
        /// этого не делает — вместо перечитывания находка
        /// </summary>
        private static void RefreshDatabase(BattleCheckRun run)
        {
            if (!EditorApplication.isPlaying)
            {
                ((IDriverEditor)Database.GetDriver()).ReloadDatabase();
                return;
            }

            run.Add(new FindingLocation(nameof(Database), 0, nameof(Database), string.Empty), nameof(Database),
                StaleDatabase,
                "в Play Mode база записей не перечитывается: о баффах судим по загруженной игрой. Точный ответ — вне " +
                "Play Mode.");
        }

        /// <summary>Находки одной способности; ничего не нашлось — одна «OK»</summary>
        private static void CheckAbility(BattleCheckRun run, AbilityPreset preset, string path)
        {
            var owner = $"{nameof(AbilityPreset)} «{preset.name}»";
            var count = run.Findings.Count;
            var composition = AbilityCompositionController.Build(preset.LaunchPlan, preset.Behaviour.Slots,
                preset.Reactions.Slots);
            foreach (var violation in composition.Violations)
                // Текст входит в ключ находки: иначе подтверждённое нарушение скрыло бы остальные нарушения способности
                run.Add(new FindingLocation(path, 0, owner, string.Empty, $"{owner}|{violation}"), preset.name,
                    Violation, violation);
            CheckHiddenKinds(run, preset.Behaviour, nameof(AbilityPreset.Behaviour), path, owner,
                $"в составе способности этого вида нет: логика не реализует {nameof(ITargetKindUser)}");
            CheckHiddenKinds(run, preset.Reactions, nameof(AbilityPreset.Reactions), path, owner,
                "в составе способности этого вида нет: виды собираются только из слотов поведения");

            if (run.Findings.Count == count)
                run.Add(new FindingLocation(path, 0, owner, string.Empty), preset.name, BattleCheckRun.Ok);
        }

        /// <summary>
        /// Логики списка, у которых есть поле вида цели, а составу они его не отдают. Реакцию, которая вид отдаёт,
        /// называет сам состав
        /// </summary>
        private static void CheckHiddenKinds(BattleCheckRun run, SlotList list, string listName, string path,
            string owner, string reason)
        {
            for (var i = 0; i < list.Slots.Count; i++)
            {
                var logic = list.Slots[i];
                if (logic is null or ITargetKindUser || FindTargetKindField(logic.GetType()) is not { } field)
                    continue;
                var typeName = logic.GetType().Name;
                run.Add(new FindingLocation(path, 0, owner, $"{listName}[{i}].{field.Name}", $"{owner}|{typeName}"),
                    typeName, HiddenKind, $"{typeName}: поле «{field.Name}» хранит вид цели, но {reason}.");
            }
        }

        /// <summary>Поле вида цели в типе логики или в его базах; приватные поля баз сам тип не отдаёт</summary>
        private static FieldInfo FindTargetKindField(Type logic)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;
            for (var type = logic; type != null; type = type.BaseType)
                foreach (var field in type.GetFields(flags))
                    if (typeof(TargetKind).IsAssignableFrom(field.FieldType))
                        return field;
            return null;
        }
    }
}
