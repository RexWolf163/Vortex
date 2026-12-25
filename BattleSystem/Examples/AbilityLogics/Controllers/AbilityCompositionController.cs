using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.AbilityLogics.Targets;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Разбор слотов способности в её состав и правила, по которым логики в одной способности сочетаются. Правила
    /// сочетания живут только здесь; настройку каждой логики сверяет <see cref="LogicRequirementController"/>, условия над
    /// логиками — <see cref="LogicConditionsController"/>, число ударов — сам план. Бой отказывает способности с
    /// нарушениями, проверка данных показывает те же строки. Логик не исполняет.
    /// </summary>
    internal static class AbilityCompositionController
    {
        private const string BehaviourSlot = "Слот поведения";
        private const string ReactionSlot = "Слот реакций";

        /// <summary>
        /// Разобрать способность. Нарушения не бросает, а собирает все. При пустом слоте дальше не разбирает: каких
        /// правил коснулась бы пропавшая логика, не узнать
        /// </summary>
        /// <param name="plan">План запуска</param>
        /// <param name="behaviour">Слоты поведения, по порядку</param>
        /// <param name="reactions">Слоты реакций, по порядку</param>
        internal static AbilityComposition Build(LaunchPlanStrategy plan, IReadOnlyList<SlotLogic> behaviour,
            IReadOnlyList<SlotLogic> reactions)
        {
            var violations = new List<string>();
            CheckEmptySlots(behaviour, BehaviourSlot, violations);
            CheckEmptySlots(reactions, ReactionSlot, violations);
            if (violations.Count > 0)
                return new AbilityComposition(new TargetKind[0], new HitComposition[0],
                    new Dictionary<SlotLogic, LogicConditions>(), 0, new IAbilityValueSource[0], violations);

            CheckRequirements(behaviour, BehaviourSlot, violations);
            CheckRequirements(reactions, ReactionSlot, violations);
            CheckReactionLogics(reactions, violations);
            var conditions = LogicConditionsController.Collect(behaviour, violations);
            var kinds = CollectKinds(behaviour, violations);
            var hits = CollectHits(behaviour, conditions);
            CheckKinds(kinds, violations);
            CheckHits(hits, violations);
            CheckHitUsers(behaviour, hits, violations);
            CheckSole<DispelDebuffs>(behaviour, violations, "Снятая черта действует до конца своего корня, и вторая " +
                "логика выбрала бы её же. Чтобы снять больше, увеличьте число в одной логике.");
            CheckSole<ReviveTarget>(behaviour, violations, "Каждое воскрешение пишет здоровье целиком: какая доля " +
                "останется, решил бы порядок слотов.");
            CheckSingle<ManaOnKill>(behaviour, violations, "Мана за убийство даётся один раз за применение.");
            CheckSingle<CritDiscount>(behaviour, violations, "Накопленная скидка одна на способность, и каждая логика " +
                "вычла бы её целиком.");
            CheckBuffs(behaviour, hits, violations);
            CheckPlan(plan, violations);
            CheckPrices(behaviour, violations);
            CheckReactions(behaviour, reactions, kinds, hits.Count > 0, violations);
            return new AbilityComposition(kinds, hits, conditions, plan is AbilityLaunchPlan own ? own.HitCount : 0,
                CollectValueSources(behaviour), violations);
        }

        /// <summary>Логики с числами для показа: по порядку слотов, цены — в конце</summary>
        private static List<IAbilityValueSource> CollectValueSources(IReadOnlyList<SlotLogic> behaviour)
        {
            var sources = new List<IAbilityValueSource>();
            var prices = new List<IAbilityValueSource>();
            foreach (var logic in behaviour)
                if (logic is IAbilityValueSource source)
                    (logic is AbilityPrice ? prices : sources).Add(source);
            sources.AddRange(prices);
            return sources;
        }

        /// <summary>В каждом слоте стоит логика; слот пуст и тогда, когда тип его логики пропал</summary>
        private static void CheckEmptySlots(IReadOnlyList<SlotLogic> slots, string list, List<string> violations)
        {
            for (var i = 0; i < slots.Count; i++)
                if (slots[i] == null)
                    violations.Add($"{list} {i} пуст: логика не выбрана или её тип пропал. Остальной состав не разобран.");
        }

        /// <summary>
        /// Вид цели и условие стоят только в поведении: целей для вида, названного одной реакцией, никто не определит, а
        /// условий реакции не читают
        /// </summary>
        private static void CheckReactionLogics(IReadOnlyList<SlotLogic> reactions, List<string> violations)
        {
            for (var i = 0; i < reactions.Count; i++)
                if (reactions[i] is ITargetKindUser)
                    violations.Add($"{Slot(reactions, i, ReactionSlot)}: реакция называет вид цели, а виды способности " +
                                   "собираются только из слотов поведения.");
                else if (reactions[i] is LogicCondition)
                    violations.Add($"{Slot(reactions, i, ReactionSlot)}: условие действует только в слотах поведения.");
        }

        /// <summary>
        /// Каждая логика настроена так, как объявила: без нужного вида обращения или кадра она в бою молчит, с чужим
        /// приоритетом читает неготовые данные, а с негодным значением делает не то, что обещает
        /// </summary>
        private static void CheckRequirements(IReadOnlyList<SlotLogic> slots, string list, List<string> violations)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                var logic = slots[i];
                var problems = LogicRequirementController.CheckAnsweredKinds(logic);
                problems.AddRange(LogicRequirementController.CheckFrameKinds(logic));
                problems.Add(LogicRequirementController.CheckPriority(logic));
                var values = LogicRequirementController.CheckValues(logic as IValueRequirement);
                if (logic is ITargetKindUser user)
                {
                    problems.Add(LogicRequirementController.CheckTargetKind(user));
                    values.AddRange(LogicRequirementController.CheckValues(user.TargetKind as IValueRequirement));
                }

                foreach (var value in values)
                    problems.Add(value.Text);
                foreach (var problem in problems)
                    if (problem != null)
                        violations.Add($"{Slot(slots, i, list)}: {problem}");
            }
        }

        /// <summary>Виды цели без повторов; повторы настроены одинаково</summary>
        private static List<TargetKind> CollectKinds(IReadOnlyList<SlotLogic> behaviour, List<string> violations)
        {
            var kinds = new List<TargetKind>();
            for (var i = 0; i < behaviour.Count; i++)
            {
                if (behaviour[i] is not ITargetKindUser { TargetKind: { } kind })
                    continue;
                var known = kinds.Find(kind.IsSameKind);
                if (known == null)
                    kinds.Add(kind);
                else if (JsonUtility.ToJson(known) != JsonUtility.ToJson(kind))
                    violations.Add($"{Slot(behaviour, i)}: вид цели {kind.GetType().Name} настроен не так, как в слоте " +
                                   "выше. Цели у одного вида общие, поэтому и настройка в способности одна.");
            }

            return kinds;
        }

        /// <summary>
        /// Удары и вклады каждого с их условиями: вклад с видом цели — к ударам этого вида, без него — ко всем
        /// </summary>
        private static List<HitComposition> CollectHits(IReadOnlyList<SlotLogic> behaviour,
            Dictionary<SlotLogic, LogicConditions> conditions)
        {
            var hits = new List<HitComposition>();
            foreach (var logic in behaviour)
            {
                if (logic is not AbilityHit hit)
                    continue;
                var contributions = new List<(HitContributionLogic, LogicConditions)>();
                foreach (var other in behaviour)
                    if (other is HitContributionLogic contribution && BelongsTo(contribution, hit))
                        contributions.Add((contribution,
                            conditions.GetValueOrDefault(contribution, LogicConditions.None)));
                hits.Add(new HitComposition(hit, contributions));
            }

            return hits;
        }

        /// <summary>«Соседи врага» — вместе с «врагом»; вид, который выбирает игрок, — с одной стороны боя</summary>
        private static void CheckKinds(List<TargetKind> kinds, List<string> violations)
        {
            if (kinds.Exists(kind => kind is AdjacentEnemiesTarget) && !kinds.Exists(kind => kind is EnemyTarget))
                violations.Add($"Вид цели {nameof(AdjacentEnemiesTarget)} стоит без вида {nameof(EnemyTarget)}: " +
                               "соседей считать не от кого.");
            foreach (var kind in kinds)
                if (kind.Choice == TargetChoice.Player && TargetsController.IsBothSides(kind))
                    violations.Add($"Вид цели {kind.GetType().Name} выбирает игрок, а зоны у него с обеих сторон боя: " +
                                   "на каждую сторону — свой выбор, и к какому отнести вид, не понять.");
        }

        /// <summary>Два удара не могут задеть одну пешку</summary>
        private static void CheckHits(List<HitComposition> hits, List<string> violations)
        {
            for (var i = 0; i < hits.Count; i++)
            {
                var hit = hits[i].Hit;
                if (hit.TargetKind == null)
                    continue;
                for (var j = i + 1; j < hits.Count; j++)
                    if (hits[j].Hit.TargetKind is { } other && CanSharePawn(hit.TargetKind, other))
                        violations.Add($"Удары {hit.GetType().Name} и {hits[j].Hit.GetType().Name} могут задеть одну " +
                                       $"пешку: виды цели {hit.TargetKind.GetType().Name} и {other.GetType().Name}.");
            }
        }

        /// <summary>Оба вида могут взять одну и ту же пешку: вид один, или их зоны пересекаются</summary>
        private static bool CanSharePawn(TargetKind first, TargetKind second) =>
            first.IsSameKind(second) || (first.Zones & second.Zones) != TargetZones.None;

        /// <summary>
        /// Вкладу, логике «после удара» и мане за убийство есть к какому удару относиться; метку вклада удар складывает
        /// </summary>
        private static void CheckHitUsers(IReadOnlyList<SlotLogic> behaviour, List<HitComposition> hits,
            List<string> violations)
        {
            for (var i = 0; i < behaviour.Count; i++)
            {
                var logic = behaviour[i];
                var contribution = logic as HitContributionLogic;
                if (contribution != null && !HitContributionLogic.IsContributionTag(contribution.Tag))
                    violations.Add($"{Slot(behaviour, i)}: метку «{contribution.Tag}» удар не складывает.");
                if (contribution == null && logic is not ManaOnKill && !Answers(logic, ExampleCallKinds.AfterHit))
                    continue;
                if (logic is ITargetKindUser { TargetKind: null })
                    continue;
                if (!hits.Exists(hit => BelongsTo(logic, hit.Hit)))
                    violations.Add(logic is ITargetKindUser user
                        ? $"{Slot(behaviour, i)}: удара с видом цели {user.TargetKind.GetType().Name} в способности нет."
                        : $"{Slot(behaviour, i)}: удара в способности нет.");
            }
        }

        /// <summary>Две логики этого типа не могут взять одну и ту же пешку</summary>
        /// <param name="behaviour">Слоты поведения</param>
        /// <param name="violations">Нарушения — дописываются в конец</param>
        /// <param name="reason">Почему нельзя и что делать, предложениями</param>
        private static void CheckSole<T>(IReadOnlyList<SlotLogic> behaviour, List<string> violations, string reason)
            where T : SupportLogic
        {
            for (var i = 0; i < behaviour.Count; i++)
            {
                if (behaviour[i] is not T { TargetKind: { } first })
                    continue;
                for (var j = i + 1; j < behaviour.Count; j++)
                    if (behaviour[j] is T { TargetKind: { } second } && CanSharePawn(first, second))
                        violations.Add($"{Slot(behaviour, j)}: может взять те же пешки, что и слот {i}. {reason}");
            }
        }

        /// <summary>Логика этого типа в способности не больше чем одна</summary>
        /// <param name="behaviour">Слоты поведения</param>
        /// <param name="violations">Нарушения — дописываются в конец</param>
        /// <param name="reason">Почему нельзя, предложением</param>
        private static void CheckSingle<T>(IReadOnlyList<SlotLogic> behaviour, List<string> violations, string reason)
        {
            var count = Count<T>(behaviour);
            if (count > 1)
                violations.Add($"Логик {typeof(T).Name} в способности {count}, а можно одну. {reason}");
        }

        /// <summary>
        /// Баффу, который ложится в завершении после попадания, нужен удар, который может задеть ту же пешку. Бафф «за
        /// удар» стоит ниже добивания того же вида: иначе он ляжет на цель, которую тут же добьют
        /// </summary>
        private static void CheckBuffs(IReadOnlyList<SlotLogic> behaviour, List<HitComposition> hits,
            List<string> violations)
        {
            for (var i = 0; i < behaviour.Count; i++)
            {
                if (behaviour[i] is not ApplyBuff { TargetKind: { } kind } buff)
                    continue;
                if (buff.Mode == BuffApplyMode.FinishIfHit &&
                    !hits.Exists(hit => hit.Hit.TargetKind is { } struck && CanSharePawn(struck, kind)))
                    violations.Add($"{Slot(behaviour, i)}: бафф ложится после попадания, а удара, который может задеть " +
                                   $"вид цели {kind.GetType().Name}, в способности нет.");
                if (buff.Mode != BuffApplyMode.EachHit)
                    continue;
                for (var j = i + 1; j < behaviour.Count; j++)
                    if (behaviour[j] is ExecuteTarget execute && kind.IsSameKind(execute.TargetKind))
                        violations.Add($"{Slot(behaviour, i)}: бафф «за удар» стоит выше добивания (слот {j}) и лёг бы " +
                                       "на цель, которую тут же добьют. Поставьте его ниже.");
            }
        }

        /// <summary>
        /// План задан, и он этого пакета: предрасчёт, оплату и удар начинают данные шагов, а их создаёт только он. Число
        /// ударов плана — в диапазоне
        /// </summary>
        private static void CheckPlan(LaunchPlanStrategy plan, List<string> violations)
        {
            if (plan == null)
                violations.Add("План запуска не задан.");
            else if (plan is not AbilityLaunchPlan own)
                violations.Add($"Способности нужен план {nameof(AbilityLaunchPlan)}, а стоит {plan.GetType().Name}: данные " +
                               "предрасчёта, оплаты и удара создаёт только первый.");
            else if (!AbilityLaunchPlan.IsValidHits(own.HitCount))
                violations.Add($"План {nameof(AbilityLaunchPlan)}: число ударов {own.HitCount}, а нужно от " +
                               $"{AbilityLaunchPlan.MinHits} до {AbilityLaunchPlan.MaxHits}.");
        }

        /// <summary>На ресурс — не больше одной логики цены</summary>
        private static void CheckPrices(IReadOnlyList<SlotLogic> behaviour, List<string> violations)
        {
            var resources = new HashSet<string>();
            for (var i = 0; i < behaviour.Count; i++)
                if (behaviour[i] is AbilityPrice price && !resources.Add(price.Resource))
                    violations.Add($"{Slot(behaviour, i)}: ценой в ресурсе «{price.Resource}» уже ведает другая логика.");
        }

        /// <summary>Реакций, на которых держится ход применения, ровно столько, сколько нужно</summary>
        private static void CheckReactions(IReadOnlyList<SlotLogic> behaviour, IReadOnlyList<SlotLogic> reactions,
            List<TargetKind> kinds, bool hasHits, List<string> violations)
        {
            Require<AvailabilityResult>(reactions, "Способности", violations);
            if (hasHits)
                Require<HitResult>(reactions, "Способности с ударом", violations);
            if (Count<ChargePrice>(behaviour) > 0)
                Require<ChargeRecovery>(reactions, "Способности с зарядами", violations);
            if (kinds.Exists(kind => kind.Choice == TargetChoice.Random))
                Require<RandomTargetsChoice>(reactions, "Способности со случайным видом цели", violations);
            else if (Count<RandomTargetsChoice>(reactions) > 0)
                violations.Add($"Реакция {nameof(RandomTargetsChoice)} стоит, а случайного вида цели в способности нет.");
        }

        private static void Require<T>(IReadOnlyList<SlotLogic> reactions, string owner, List<string> violations)
        {
            var count = Count<T>(reactions);
            if (count != 1)
                violations.Add($"{owner} нужна одна реакция {typeof(T).Name}, а стоит {count}.");
        }

        private static int Count<T>(IReadOnlyList<SlotLogic> slots)
        {
            var count = 0;
            foreach (var logic in slots)
                if (logic is T)
                    count++;
            return count;
        }

        /// <summary>Логика относится к удару: вида цели не называет или называет тот же</summary>
        private static bool BelongsTo(SlotLogic logic, AbilityHit hit) =>
            logic is not ITargetKindUser user || user.TargetKind != null && user.TargetKind.IsSameKind(hit.TargetKind);

        private static bool Answers(SlotLogic logic, string callKind)
        {
            foreach (var kind in logic.AnsweredKinds)
                if (kind == callKind)
                    return true;
            return false;
        }

        private static string Slot(IReadOnlyList<SlotLogic> slots, int index, string list = BehaviourSlot) =>
            $"{list} {index} ({slots[index].GetType().Name})";
    }
}
