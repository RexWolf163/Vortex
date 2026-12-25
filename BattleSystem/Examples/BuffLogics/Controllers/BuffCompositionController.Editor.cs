#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Правила, по которым логики сочетаются в одном баффе: срок и его реакция, повторное наложение, логики, которые
    /// стоят парой со своей реакцией, условия над логиками, кто пишет силу и кому она нужна, нулевой старт полей.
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
            CheckPair<Bleeding, BleedingReaction>(behaviour, reactions, violations);
            CheckPair<HealthLossDampening, HealthLossDampeningReaction>(behaviour, reactions, violations);
            CheckPair<TriggersDuration, SkippedTurnReaction>(behaviour, reactions, violations);
            AbilityLogicsBus.CheckConditions(behaviour, violations);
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
        /// Сроков один или два, и два — только если один из них в срабатываниях; у срока в ходах или получениях урона есть
        /// реакция, и она отвечает на все кадры, которыми он меряется. На «остаток баффа» отвечает только срок
        /// </summary>
        private static void CheckDuration(IReadOnlyList<SlotLogic> behaviour, IReadOnlyList<SlotLogic> reactions,
            List<string> violations)
        {
            var triggers = Collect<TriggersDuration>(behaviour);
            var durations = Collect<BuffDuration>(behaviour);
            durations.RemoveAll(duration => duration is TriggersDuration);
            var durationReactions = Collect<BuffDurationReaction>(reactions);
            if (durations.Count + triggers.Count == 0)
                violations.Add($"Срока ({nameof(BuffDuration)}) в поведении нет: бафф не закончится.");
            else if (durations.Count > 1 || triggers.Count > 1)
                violations.Add($"Сроков в ходах или получениях урона — {durations.Count}, в срабатываниях — " +
                               $"{triggers.Count}, а можно не больше одного каждого вида.");
            else if (durations.Count != durationReactions.Count)
                violations.Add($"{nameof(BuffDurationReaction)} в реакциях — {durationReactions.Count}, а нужно " +
                               $"{durations.Count}: по одной на срок в ходах или получениях урона.");
            CheckTriggers(behaviour, triggers, violations);

            for (var i = 0; i < behaviour.Count; i++)
                if (behaviour[i] is not BuffDuration && Contains(behaviour[i].AnsweredKinds,
                        ExampleCallKinds.BuffRemaining))
                    violations.Add($"{BehaviourSlot} {i} ({behaviour[i].GetType().Name}) отвечает на «остаток баффа», а " +
                                   $"на этот вид отвечает только {nameof(BuffDuration)}.");

            if (durations.Count != 1 || durationReactions.Count != 1)
                return;

            foreach (var frameKind in durations[0].FrameKinds)
                if (!Contains(durationReactions[0].FrameKinds, frameKind))
                    violations.Add($"{nameof(BuffDurationReaction)} не отвечает на «{frameKind}», а срок меряется по " +
                                   "этому кадру.");

            if (durations[0] is HitsDuration && triggers.Count == 0 && Collect<Bleeding>(behaviour).Count > 0)
                violations.Add($"{nameof(Bleeding)} с единственным сроком {nameof(HitsDuration)}: свой урон срок баффа " +
                               $"не тратит, кровотечение не закончится. Нужен {nameof(TurnsDuration)} или " +
                               $"{nameof(TriggersDuration)}.");
        }

        /// <summary>Счётчик стоит над логикой, у которой есть срабатывания: иначе тратить его нечему</summary>
        private static void CheckTriggers(IReadOnlyList<SlotLogic> behaviour, List<TriggersDuration> counters,
            List<string> violations)
        {
            foreach (var counter in counters)
            {
                var governed = AbilityLogicsBus.GetGoverned(behaviour, counter);
                if (governed is ITriggeredLogic { HasTriggers: true })
                    continue;
                violations.Add($"{nameof(TriggersDuration)} считает срабатывания логики под собой, а " +
                               (governed == null ? "ниже логики нет" : $"у {governed.GetType().Name} их нет") +
                               $". Ставьте его прямо над {nameof(Bleeding)}, {nameof(HealthLossDampening)} или " +
                               $"{nameof(MarkBuff)} с признаком {nameof(BuffMark.ActionBlocked)}.");
            }
        }

        /// <summary>Логика и её реакция стоят только парой и по одной</summary>
        private static void CheckPair<TLogic, TReaction>(IReadOnlyList<SlotLogic> behaviour,
            IReadOnlyList<SlotLogic> reactions, List<string> violations)
            where TLogic : SlotLogic where TReaction : BuffReaction
        {
            var count = Collect<TLogic>(behaviour).Count;
            var reactionCount = Collect<TReaction>(reactions).Count;
            if (count == 0 && reactionCount == 0 || count == 1 && reactionCount == 1)
                return;
            violations.Add($"{typeof(TLogic).Name} в поведении — {count}, {typeof(TReaction).Name} в реакциях — " +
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
                        or BuffFieldKeys.DamageType or BuffFieldKeys.Triggers)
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
