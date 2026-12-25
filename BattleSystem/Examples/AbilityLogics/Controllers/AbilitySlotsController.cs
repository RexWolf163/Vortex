using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Чтение способности: какая черта — способность, кто её владелец, что стоит в её слотах. Состав разбирается один раз
    /// на описание способности. Логик не вызывает.
    /// </summary>
    internal static class AbilitySlotsController
    {
        /// <summary>Описания способностей по id пресета; null — ещё не собраны</summary>
        private static Dictionary<string, AbilityDefinition> _definitions;

        /// <summary>Разобранные составы — и верные, и с нарушениями</summary>
        private static readonly Dictionary<AbilityDefinition, AbilityComposition> Compositions = new();

        /// <summary>Черта — способность</summary>
        /// <param name="trait">Черта</param>
        internal static bool IsAbility(TraitInstance trait) => TryGetDefinition(trait, out _);

        /// <summary>Способности пешки в порядке черт; действуют ли они сейчас, не важно</summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Новый список</returns>
        internal static List<TraitInstance> GetAbilities(ExamplePawn pawn)
        {
            var abilities = new List<TraitInstance>();
            foreach (var entry in pawn.Carriers)
                if (entry.Carrier is TraitInstance trait && IsAbility(trait))
                    abilities.Add(trait);
            return abilities;
        }

        /// <summary>
        /// Состав способности. Разбирается при первом обращении, поодиночке: ошибка в чужом пресете этой способности не
        /// мешает
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <exception cref="InvalidOperationException">
        /// Черта — не способность, или правила сочетания логик нарушены: в тексте — все нарушения сразу
        /// </exception>
        internal static AbilityComposition GetComposition(TraitInstance ability)
        {
            if (!TryGetDefinition(ability, out var definition))
                throw new InvalidOperationException($"{ability} — не способность: такой записи в Database нет.");
            if (!Compositions.TryGetValue(definition, out var composition))
            {
                composition = AbilityCompositionController.Build(definition.LaunchPlan, definition.Behaviour.Slots,
                    definition.Reactions.Slots);
                Compositions.Add(definition, composition);
            }

            return composition.Violations.Count == 0
                ? composition
                : throw new InvalidOperationException(
                    $"{ability}: способность собрана неверно.\n{string.Join("\n", composition.Violations)}");
        }

        /// <summary>Условия логики в этой способности: шанс и порог из слотов прямо над ней</summary>
        /// <param name="ability">Способность</param>
        /// <param name="logic">Логика из её поведения</param>
        /// <exception cref="InvalidOperationException">Черта — не способность, или она собрана неверно</exception>
        internal static LogicConditions GetConditions(TraitInstance ability, SlotLogic logic) =>
            GetComposition(ability).GetConditions(logic);

        /// <summary>Слоты поведения способности, по порядку</summary>
        /// <param name="ability">Способность</param>
        /// <exception cref="InvalidOperationException">Черта — не способность</exception>
        internal static IReadOnlyList<SlotLogic> GetBehaviour(TraitInstance ability) =>
            TryGetDefinition(ability, out var definition)
                ? definition.Behaviour.Slots
                : throw new InvalidOperationException($"{ability} — не способность: такой записи в Database нет.");

        /// <summary>Пешка-владелец способности</summary>
        /// <param name="ability">Способность</param>
        /// <exception cref="InvalidOperationException">Владелец — не пешка образца</exception>
        internal static ExamplePawn GetOwner(TraitInstance ability) =>
            ability.Owner as ExamplePawn ?? throw new InvalidOperationException(
                $"Владелец способности {ability} — {ability.Owner}, а не пешка образца.");

        /// <summary>Способность, которая исполняет кадр</summary>
        /// <param name="metadata">Метаданные кадра</param>
        /// <exception cref="InvalidOperationException">Исполнитель — не черта</exception>
        internal static TraitInstance GetExecutor(CallMetadata metadata) =>
            metadata.Executor as TraitInstance ?? throw new InvalidOperationException(
                $"Кадр «{metadata.CallKind}»: исполнитель {metadata.Executor} — не черта.");

        /// <summary>
        /// Логики способности, которые отвечают на вид обращения, в порядке слотов: отбирает сама черта — те же логики
        /// исполнит основа
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="callKind">Вид обращения</param>
        internal static List<SlotLogic> GetLogics(TraitInstance ability, string callKind)
        {
            var logics = new List<SlotLogic>();
            ((ILogicCarrier)ability).CollectLogics(callKind, logics);
            return logics;
        }

        /// <summary>Забыть собранные описания и составы: следующее чтение соберёт их заново</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            _definitions = null;
            Compositions.Clear();
        }

        private static bool TryGetDefinition(TraitInstance trait, out AbilityDefinition definition)
        {
            _definitions ??= CollectDefinitions();
            return _definitions.TryGetValue(trait.PresetId, out definition);
        }

        private static Dictionary<string, AbilityDefinition> CollectDefinitions()
        {
            var records = Database.GetRecords<AbilityDefinition>();
            var definitions = new Dictionary<string, AbilityDefinition>(records.Length, StringComparer.Ordinal);
            foreach (var record in records)
                definitions.Add(record.GuidPreset, record);
            return definitions;
        }
    }
}
