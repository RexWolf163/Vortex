using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DatabaseSystem.Presets;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.LogicBase.Editor.DataTests
{
    /// <summary>
    /// Размещение логик семейств в пресетах черт: в списке реакций — только игровые реакции, в списке сверки баффа —
    /// только стратегии совмещения; любая другая логика в этих списках — ошибка.
    /// </summary>
    /// <remarks>
    /// Обходит пресеты всех неабстрактных наследников <c>TraitPreset&lt;T&gt;</c> проекта, кроме исключённых папок;
    /// списки читает через публичные свойства пресетов (<c>Reactions</c>, у баффа — <c>NewcomerCheck</c>). По находке
    /// на каждую логику списка; пустой слот (в том числе слот с пропавшим типом — его Unity отдаёт пустым) не находка
    /// этой проверки: его ловят самопроверка пресета и проверка пропавших скриптов. Только читает.
    /// </remarks>
    public sealed class ReactionPlacementCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-logicbase-placement";

        private const string ReactionsList = nameof(BuffPreset.Reactions);
        private const string NewcomerCheckList = nameof(BuffPreset.NewcomerCheck);
        private const string CategoryOk = "ok";
        private const string CategoryStrategyInReactions = "strategy-in-reactions";
        private const string CategoryReactionInCheck = "reaction-in-check";
        private const string CategoryForeign = "foreign";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryStrategyInReactions, "Стратегия совмещения в списке реакций", FindingSeverity.Error),
            new(CategoryReactionInCheck, "Игровая реакция в списке сверки", FindingSeverity.Error),
            new(CategoryForeign, "Логика не из семейства списка", FindingSeverity.Error),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Reaction Placement";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var paths = CollectPresetPaths(settings);
            var findings = new List<CheckFinding>();
            var index = 0;
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)index++ / paths.Count))
                    throw new OperationCanceledException();

                var preset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                var owner = $"{preset.GetType().Name} «{preset.name}»";
                CheckList(findings, ReadReactions(preset), path, owner, ReactionsList, isNewcomerCheck: false);
                if (preset is BuffPreset buff)
                    CheckList(findings, buff.NewcomerCheck, path, owner, NewcomerCheckList, isNewcomerCheck: true);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, paths.Count, 0);
        }

        /// <summary>Пути ассетов-пресетов черт всех неабстрактных наследников <c>TraitPreset&lt;T&gt;</c></summary>
        private static List<string> CollectPresetPaths(DataTestsSettings settings)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var type in TypeCache.GetTypesDerivedFrom<IRecordPreset>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters || !IsTraitPreset(type))
                    continue;
                foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    // Фильтр «t:» ищет по короткому имени: одноимённый тип другого пространства имён — не пресет черты
                    if (AssetDatabase.GetMainAssetTypeAtPath(path) != type)
                        continue;
                    if (!ProjectFiles.IsExcluded(path, settings))
                        paths.Add(path);
                }
            }

            return new List<string>(paths);
        }

        /// <summary>Тип — наследник <c>TraitPreset&lt;T&gt;</c></summary>
        /// <param name="type">Тип пресета</param>
        private static bool IsTraitPreset(Type type)
        {
            for (var current = type.BaseType; current != null; current = current.BaseType)
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(TraitPreset<>))
                    return true;
            return false;
        }

        /// <summary>
        /// Список реакций пресета черты — публичное свойство <c>Reactions</c> обобщённой базы пресетов (необобщённого
        /// входа у неё нет, поэтому — отражением по имени, которое проверяет компилятор)
        /// </summary>
        /// <param name="preset">Пресет черты</param>
        /// <exception cref="InvalidOperationException">У пресета нет публичного списка реакций</exception>
        private static SlotList ReadReactions(ScriptableObject preset)
        {
            var property = preset.GetType().GetProperty(ReactionsList);
            if (property?.GetValue(preset) is SlotList reactions)
                return reactions;
            throw new InvalidOperationException(
                $"Пресет черты {preset.name} ({preset.GetType().Name}): нет публичного списка «{ReactionsList}».");
        }

        /// <summary>Находки по логикам одного списка пресета</summary>
        private static void CheckList(List<CheckFinding> findings, SlotList list, string path, string owner,
            string listName, bool isNewcomerCheck)
        {
            var slots = list.Slots;
            for (var i = 0; i < slots.Count; i++)
            {
                var logic = slots[i];
                if (logic == null)
                    continue;

                var location = new FindingLocation(path, 0, owner, $"{listName}[{i}]", owner);
                var typeName = logic.GetType().Name;
                findings.Add(new CheckFinding(location, typeName, null, Categorize(logic, isNewcomerCheck),
                    $"{listName}[{i}]: {typeName}"));
            }
        }

        /// <summary>Категория логики в списке</summary>
        /// <param name="logic">Логика слота</param>
        /// <param name="isNewcomerCheck">Список сверки баффа</param>
        private static string Categorize(object logic, bool isNewcomerCheck)
        {
            if (isNewcomerCheck)
                return logic is StackingStrategy ? CategoryOk
                    : logic is GameReaction ? CategoryReactionInCheck
                    : CategoryForeign;
            return logic is GameReaction ? CategoryOk
                : logic is StackingStrategy ? CategoryStrategyInReactions
                : CategoryForeign;
        }

        [MenuItem(DataTestsMenu.Root + "Battle Reaction Placement", false, DataTestsMenu.ChecksPriority + 60)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<ReactionPlacementCheck>();
    }
}
