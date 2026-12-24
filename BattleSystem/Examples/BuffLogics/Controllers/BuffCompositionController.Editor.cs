#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Правила, по которым логики сочетаются в одном баффе: срок и его реакция, повторное наложение, пара кровотечения,
    /// кто пишет силу и кому она нужна, нулевой старт полей.
    /// </summary>
    /// <remarks>
    /// Только для редактора: бой состав баффа не разбирает, нарушение в нём проявится исключением или неверным действием.
    /// Настройку логики по одной, объявление полей и пустой список сверки проверяет самопроверка пресета. Логик не
    /// исполняет.
    /// </remarks>
    internal static class BuffCompositionController
    {
        private const string BehaviourSlot = "Слот поведения";
        private const string ReactionSlot = "Слот реакций";
        private const string NewcomerSlot = "Слот сверки новичка";

        /// <summary>
        /// Найти все нарушения состава, по фразе на каждое. При пустом слоте дальше не разбирает: каких правил коснулась
        /// бы пропавшая логика, не узнать
        /// </summary>
        /// <param name="behaviour">Слоты поведения, по порядку</param>
        /// <param name="reactions">Слоты реакций, по порядку</param>
        /// <param name="newcomerCheck">Слоты сверки новичка, по порядку</param>
        /// <param name="declarations">Объявления полей баффа</param>
        internal static IReadOnlyList<string> FindViolations(IReadOnlyList<SlotLogic> behaviour,
            IReadOnlyList<SlotLogic> reactions, IReadOnlyList<SlotLogic> newcomerCheck,
            IReadOnlyList<FieldDeclaration> declarations)
        {
            var violations = new List<string>();
            CheckEmptySlots(behaviour, BehaviourSlot, violations);
            CheckEmptySlots(reactions, ReactionSlot, violations);
            CheckEmptySlots(newcomerCheck, NewcomerSlot, violations);
            if (violations.Count > 0)
                return violations;

            CheckDuration(behaviour, reactions, violations);
            CheckSole(Collect<BuffRepeat>(newcomerCheck).Count, nameof(BuffRepeat), "в списке сверки новичка",
                violations);
            CheckBleeding(behaviour, reactions, violations);
            CheckStrength(behaviour, violations);
            CheckStartValues(declarations, violations);
            return violations;
        }

        /// <summary>В каждом слоте стоит логика; слот пуст и тогда, когда тип его логики пропал</summary>
        private static void CheckEmptySlots(IReadOnlyList<SlotLogic> slots, string list, List<string> violations)
        {
            for (var i = 0; i < slots.Count; i++)
                if (slots[i] == null)
                    violations.Add($"{list} {i} пуст: логика не выбрана или её тип пропал. Остальной состав не разобран.");
        }

        /// <summary>
        /// Срок и его реакция — ровно по одной, на «остаток баффа» отвечает только срок, а реакция — на кадр, которым
        /// срок меряется
        /// </summary>
        private static void CheckDuration(IReadOnlyList<SlotLogic> behaviour, IReadOnlyList<SlotLogic> reactions,
            List<string> violations)
        {
            var durations = Collect<BuffDuration>(behaviour);
            var durationReactions = Collect<BuffDurationReaction>(reactions);
            CheckSole(durations.Count, nameof(BuffDuration), "в поведении", violations);
            CheckSole(durationReactions.Count, nameof(BuffDurationReaction), "в реакциях", violations);

            for (var i = 0; i < behaviour.Count; i++)
                if (behaviour[i] is not BuffDuration && Contains(behaviour[i].AnsweredKinds,
                        ExampleCallKinds.BuffRemaining))
                    violations.Add($"{BehaviourSlot} {i} ({behaviour[i].GetType().Name}) отвечает на «остаток баффа», а " +
                                   $"на этот вид отвечает только {nameof(BuffDuration)}.");

            if (durations.Count != 1 || durationReactions.Count != 1)
                return;

            var unit = durations[0].Unit;
            if (!Enum.IsDefined(typeof(BuffDurationUnit), unit))
            {
                violations.Add($"Единица срока «{unit}» неизвестна: выберите её заново в {nameof(BuffDuration)}.");
                return;
            }

            var frameKind = BuffDurationReaction.GetFrameKind(unit);
            if (!Contains(durationReactions[0].FrameKinds, frameKind))
                violations.Add($"{nameof(BuffDurationReaction)} не отвечает на «{frameKind}», а срок меряется по этому " +
                               "кадру.");
        }

        /// <summary>Кровотечение и его реакция стоят только парой и по одной</summary>
        private static void CheckBleeding(IReadOnlyList<SlotLogic> behaviour, IReadOnlyList<SlotLogic> reactions,
            List<string> violations)
        {
            var count = Collect<Bleeding>(behaviour).Count;
            var reactionCount = Collect<BleedingReaction>(reactions).Count;
            if (count == 0 && reactionCount == 0 || count == 1 && reactionCount == 1)
                return;
            violations.Add($"{nameof(Bleeding)} в поведении — {count}, {nameof(BleedingReaction)} в реакциях — " +
                           $"{reactionCount}: нужны обе и по одной.");
        }

        /// <summary>
        /// Силу пишет не больше чем одна логика, а логикам, которые отдают силу модификатором, её пишет
        /// <see cref="AbilityStrength"/>: у кровотечения сила — урон. Признаку сила не нужна
        /// </summary>
        private static void CheckStrength(IReadOnlyList<SlotLogic> behaviour, List<string> violations)
        {
            var strengthCount = Collect<AbilityStrength>(behaviour).Count;
            var writers = strengthCount + Collect<Bleeding>(behaviour).Count;
            if (writers > 1)
                violations.Add($"Силу баффа пишут логики {nameof(AbilityStrength)} и {nameof(Bleeding)}, всего — " +
                               $"{writers}: останется записанное последней.");
            if (strengthCount > 0)
                return;

            for (var i = 0; i < behaviour.Count; i++)
                if (behaviour[i] is BuffModifierLogic and not MarkBuff)
                    violations.Add($"{BehaviourSlot} {i} ({behaviour[i].GetType().Name}) отдаёт силу баффа, а " +
                                   $"{nameof(AbilityStrength)} в поведении нет.");
        }

        /// <summary>Поля баффа начинаются с 0: значения пишет наложение, а остаток 0 — ещё не действующий бафф</summary>
        private static void CheckStartValues(IReadOnlyList<FieldDeclaration> declarations, List<string> violations)
        {
            foreach (var declaration in declarations)
                if (declaration.StartValue != 0 && declaration.Key is BuffFieldKeys.Remaining or BuffFieldKeys.Strength
                        or BuffFieldKeys.DamageType)
                    violations.Add($"Поле «{declaration.Key}» начинается с {declaration.StartValue}, а должно с 0: его " +
                                   "пишет наложение.");
        }

        private static void CheckSole(int count, string logic, string place, List<string> violations)
        {
            if (count != 1)
                violations.Add($"{logic} {place} — {count}, а нужна ровно одна.");
        }

        private static List<T> Collect<T>(IReadOnlyList<SlotLogic> slots) where T : SlotLogic
        {
            var found = new List<T>();
            foreach (var logic in slots)
                if (logic is T typed)
                    found.Add(typed);
            return found;
        }

        private static bool Contains(IEnumerable<string> kinds, string kind)
        {
            foreach (var candidate in kinds)
                if (string.Equals(candidate, kind, StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
#endif
