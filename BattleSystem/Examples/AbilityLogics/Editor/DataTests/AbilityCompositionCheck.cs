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
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>
    /// Состав способностей: пресет разбирает тот же контроллер, что и бой, и каждое нарушение — отдельная находка. Кроме
    /// того, логика с полем вида цели обязана отдавать его составу, иначе правила её вида не видят.
    /// </summary>
    /// <remarks>
    /// Настройку логик по одной и роли списков проверяет самопроверка пресета; строки о настройке логики совпадают с
    /// ней — источник общий. Бафф ищется в базе записей, как в бою; перед обходом она перечитывается, а самопроверка
    /// пользуется той, что в памяти, — о баффе ответы могут разойтись. В Play Mode база не перечитывается, об этом
    /// отдельная находка. Ассеты не меняет.
    /// </remarks>
    public sealed class AbilityCompositionCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-ability-composition";

        private const string CategoryOk = "ok";
        private const string CategoryViolation = "violation";
        private const string CategoryHiddenKind = "hidden-target-kind";
        private const string CategoryStaleDatabase = "stale-database";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryViolation, "Способность собрана неверно", FindingSeverity.Error),
            new(CategoryHiddenKind, "Состав не видит вида цели логики", FindingSeverity.Error),
            new(CategoryStaleDatabase, "База записей не перечитана", FindingSeverity.Warning),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Ability Composition";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var paths = PresetFiles.Collect<AbilityPreset>(settings);
            var findings = new List<CheckFinding>();
            if (paths.Count > 0)
                RefreshDatabase(findings);
            var index = 0;
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)index++ / paths.Count))
                    throw new OperationCanceledException();

                CheckAbility(findings, AssetDatabase.LoadAssetAtPath<AbilityPreset>(path), path);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, paths.Count, 0);
        }

        /// <summary>
        /// Перечитать базу записей: та, что в памяти, не замечает новых и удалённых пресетов баффов. В Play Mode драйвер
        /// этого не делает — вместо перечитывания находка
        /// </summary>
        private static void RefreshDatabase(List<CheckFinding> findings)
        {
            if (!EditorApplication.isPlaying)
            {
                ((IDriverEditor)Database.GetDriver()).ReloadDatabase();
                return;
            }

            findings.Add(new CheckFinding(
                new FindingLocation(nameof(Database), 0, nameof(Database), string.Empty), nameof(Database), null,
                CategoryStaleDatabase,
                "в Play Mode база записей не перечитывается: о баффах судим по загруженной игрой. Точный ответ — вне " +
                "Play Mode."));
        }

        /// <summary>Находки одной способности; ничего не нашлось — одна «OK»</summary>
        private static void CheckAbility(List<CheckFinding> findings, AbilityPreset preset, string path)
        {
            var owner = $"{nameof(AbilityPreset)} «{preset.name}»";
            var count = findings.Count;
            var composition = AbilityCompositionController.Build(preset.LaunchPlan, preset.Behaviour.Slots,
                preset.Reactions.Slots);
            foreach (var violation in composition.Violations)
                // Текст входит в ключ находки: иначе подтверждённое нарушение скрыло бы остальные нарушения способности
                findings.Add(new CheckFinding(
                    new FindingLocation(path, 0, owner, string.Empty, $"{owner}|{violation}"), preset.name, null,
                    CategoryViolation, violation));
            CheckHiddenKinds(findings, preset.Behaviour, nameof(AbilityPreset.Behaviour), path, owner,
                $"в составе способности этого вида нет: логика не реализует {nameof(ITargetKindUser)}");
            CheckHiddenKinds(findings, preset.Reactions, nameof(AbilityPreset.Reactions), path, owner,
                "в составе способности этого вида нет: виды собираются только из слотов поведения");

            if (findings.Count == count)
                findings.Add(new CheckFinding(new FindingLocation(path, 0, owner, string.Empty, owner), preset.name,
                    null, CategoryOk));
        }

        /// <summary>
        /// Логики списка, у которых есть поле вида цели, а составу они его не отдают. Реакцию, которая вид отдаёт,
        /// называет сам состав
        /// </summary>
        private static void CheckHiddenKinds(List<CheckFinding> findings, SlotList list, string listName, string path,
            string owner, string reason)
        {
            for (var i = 0; i < list.Slots.Count; i++)
            {
                var logic = list.Slots[i];
                if (logic is null or ITargetKindUser || FindTargetKindField(logic.GetType()) is not { } field)
                    continue;
                var typeName = logic.GetType().Name;
                findings.Add(new CheckFinding(
                    new FindingLocation(path, 0, owner, $"{listName}[{i}].{field.Name}", $"{owner}|{typeName}"),
                    typeName, null, CategoryHiddenKind,
                    $"{typeName}: поле «{field.Name}» хранит вид цели, но {reason}."));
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

        [MenuItem(DataTestsMenu.Root + "Battle Ability Composition", false, DataTestsMenu.ChecksPriority + 63)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<AbilityCompositionCheck>();
    }
}
