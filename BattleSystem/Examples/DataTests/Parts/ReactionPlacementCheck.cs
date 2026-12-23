using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DatabaseSystem.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Размещение логик семейств в пресетах черт: в списке реакций — только игровые реакции, в списке сверки баффа —
    /// только стратегии совмещения; любая другая логика в этих списках — ошибка.
    /// </summary>
    /// <remarks>
    /// Обходит пресеты всех неабстрактных наследников <c>TraitPreset&lt;T&gt;</c> проекта, кроме исключённых папок;
    /// списки читает через публичные свойства пресетов (<c>Reactions</c>, у баффа — <c>NewcomerCheck</c>). По находке
    /// на каждую логику списка; пустой слот (в том числе слот с пропавшим типом — его Unity отдаёт пустым) не находка
    /// этой проверки: его ловят самопроверка пресета и проверка пропавших скриптов.
    /// </remarks>
    internal sealed class ReactionPlacementCheck : IBattleCheckPart
    {
        private const string ReactionsList = nameof(BuffPreset.Reactions);
        private const string NewcomerCheckList = nameof(BuffPreset.NewcomerCheck);

        private static readonly FindingCategory StrategyInReactions = new("strategy-in-reactions",
            "Стратегия совмещения в списке реакций", FindingSeverity.Error);

        private static readonly FindingCategory ReactionInCheck = new("reaction-in-check",
            "Игровая реакция в списке сверки", FindingSeverity.Error);

        private static readonly FindingCategory Foreign = new("foreign", "Логика не из семейства списка",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } =
            new[] { StrategyInReactions, ReactionInCheck, Foreign };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            foreach (var (path, preset) in run.Load<ScriptableObject>(run.FindPresets(FindPresetTypes())))
            {
                var owner = $"{preset.GetType().Name} «{preset.name}»";
                CheckList(run, ReadReactions(preset), path, owner, ReactionsList, isNewcomerCheck: false);
                if (preset is BuffPreset buff)
                    CheckList(run, buff.NewcomerCheck, path, owner, NewcomerCheckList, isNewcomerCheck: true);
            }
        }

        /// <summary>Все неабстрактные наследники <c>TraitPreset&lt;T&gt;</c></summary>
        private static Type[] FindPresetTypes()
        {
            var types = new List<Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<IRecordPreset>())
                if (!type.IsAbstract && !type.ContainsGenericParameters && IsTraitPreset(type))
                    types.Add(type);
            return types.ToArray();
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
        private static void CheckList(BattleCheckRun run, SlotList list, string path, string owner, string listName,
            bool isNewcomerCheck)
        {
            var slots = list.Slots;
            for (var i = 0; i < slots.Count; i++)
            {
                var logic = slots[i];
                if (logic == null)
                    continue;

                var typeName = logic.GetType().Name;
                run.Add(new FindingLocation(path, 0, owner, $"{listName}[{i}]"), typeName,
                    Categorize(logic, isNewcomerCheck), $"{listName}[{i}]: {typeName}");
            }
        }

        /// <summary>Вид находки для логики в списке</summary>
        /// <param name="logic">Логика слота</param>
        /// <param name="isNewcomerCheck">Список сверки баффа</param>
        private static FindingCategory Categorize(SlotLogic logic, bool isNewcomerCheck)
        {
            if (isNewcomerCheck)
                return logic is StackingStrategy ? BattleCheckRun.Ok
                    : logic is GameReaction ? ReactionInCheck
                    : Foreign;
            return logic is GameReaction ? BattleCheckRun.Ok
                : logic is StackingStrategy ? StrategyInReactions
                : Foreign;
        }
    }
}
