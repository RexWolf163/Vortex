using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.AI.Abstractions;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>
    /// Обычный ИИ: спасает своих с малым здоровьем, затем берёт первую полезную способность от дорогой к дешёвой; роль
    /// задаёт настройка.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Лечение ниже порога — раньше всего; среди лечащих берётся та, что даёт больше здоровья за единицу цены.</item>
    /// <item>Выше порога лечит, только если ни у кого из вылеченных здоровье не упрётся в максимум.</item>
    /// <item>Способность с баффами ждёт «места» — цели, на которой такого баффа нет; баффы из списка безусловных не
    /// ждут. Задевает группу — хватает одной такой цели.</item>
    /// <item>Способность без ударов, лечения и баффов берётся, только если проба показала хоть какое-то действие.</item>
    /// <item>При равенстве выигрывает первый: способность — по порядку у пешки, цель — по порядку в составе.</item>
    /// </list>
    /// Имена полей заморожены: на них держатся данные ассетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class UsualAi : PawnAi
    {
        private const int MinThreshold = 1;
        private const int MaxThreshold = 100;

        [SerializeField, ValueDropdown("@ClassOptions()"),
         Tooltip("Кого бить первым — классы по порядку, без повторов. Класс не из списка — после всех.")]
        private List<string> attackOrder = new() { "Heal", "Mage", "Trikster" };

        [SerializeField, ValueDropdown("@ClassOptions()"),
         Tooltip("Кого лечить и усиливать первым — классы по порядку, без повторов. Класс не из списка — после всех.")]
        private List<string> healOrder = new();

        [SerializeField, Range(MinThreshold, MaxThreshold),
         Tooltip("Порог здоровья, %: своих, у кого меньше, лечат раньше любых других действий.")]
        private int healthThreshold = 30;

        [SerializeField, Tooltip("Когда лечить тех, кто выше порога: в общем порядке или раньше остальных способностей.")]
        private FullHealOrder fullHeal = FullHealOrder.Common;

        [SerializeField, DbRecord(typeof(BuffDefinition), RecordTypes.Singleton),
         Tooltip("Безусловные баффы и дебаффы: их накладывают, даже если они уже висят на цели. Остальные ждут цель, где " +
                 "их нет.")]
        private List<string> repeatedBuffs = new();

        /// <summary>Описание поведения с текущей настройкой</summary>
        public override string Description =>
            $"Лечит своих, у кого меньше {healthThreshold} % здоровья, — раньше всего. Затем берёт первую полезную " +
            "способность от дорогой к дешёвой; лечение без потерь — " +
            (fullHeal == FullHealOrder.BeforeOthers ? "раньше остальных" : "в общем порядке") +
            $". Бьёт первыми: {Join(attackOrder)}. Лечит и усиливает первыми: {Join(healOrder)}. Баффов без ожидания " +
            $"места: {repeatedBuffs.Count}.";

        /// <summary>Решить, что сделать сейчас</summary>
        public override async UniTask<AiDecision> Decide(AiSituation situation)
        {
            var abilities = UsualAiAbility.Collect(situation);
            var trial = await FindUrgentHeal(situation, abilities) ?? await FindUseful(situation, abilities);
            return trial != null ? AiDecision.Use(trial) : AiDecision.EndTurn("полезных способностей не осталось");
        }

        /// <summary>
        /// Лечение ниже порога: раненые по порядку лечения; вылечить нечем — следующий. Среди способностей — наибольшая
        /// отдача
        /// </summary>
        private async UniTask<AbilityTrial> FindUrgentHeal(AiSituation situation,
            IReadOnlyList<UsualAiAbility> abilities)
        {
            var wounded = situation.Allies.Where(pawn => UsualAiHealth.GetShare(pawn) * 100 < healthThreshold);
            foreach (var pawn in OrderForHealing(wounded))
            {
                AbilityTrial best = null;
                foreach (var ability in abilities)
                {
                    if (ability.IsHit || ability.Allies != null && !ability.Allies.Contains(pawn))
                        continue;
                    foreach (var enemy in OrderForAttack(ability.Enemies))
                    {
                        var ally = ability.Allies == null ? null : pawn;
                        var trial = await situation.RunTrial(ability.Forecast, UsualAiAbility.Select(ally, enemy));
                        if (trial.Answer.IsAllowed && UsualAiHealth.IsHealed(trial, situation, pawn) &&
                            (best == null || UsualAiHealth.IsBetter(trial, best, situation)))
                            best = trial;
                    }
                }

                if (best != null)
                    return best;
            }

            return null;
        }

        /// <summary>Первая полезная способность; лечение без потерь — раньше всех, если так настроено</summary>
        private async UniTask<AbilityTrial> FindUseful(AiSituation situation, IReadOnlyList<UsualAiAbility> abilities)
        {
            var found = new Dictionary<UsualAiAbility, AbilityTrial>();
            if (fullHeal == FullHealOrder.BeforeOthers)
                foreach (var ability in abilities)
                {
                    if (ability.IsHit)
                        continue;
                    var support = await FindSupport(situation, ability);
                    if (support != null && UsualAiHealth.GetHealed(support, situation).Count > 0)
                        return support;
                    found.Add(ability, support);
                }

            foreach (var ability in abilities)
            {
                if (!found.TryGetValue(ability, out var trial))
                    trial = ability.IsHit
                        ? await FindHit(situation, ability)
                        : await FindSupport(situation, ability);
                if (trial != null)
                    return trial;
            }

            return null;
        }

        /// <summary>
        /// Удар: среди врагов, где есть место баффам, — первый по порядку класс, в нём — наибольшая доля снятого
        /// здоровья. Своего, если его тоже выбирают, не перебирает
        /// </summary>
        private async UniTask<AbilityTrial> FindHit(AiSituation situation, UsualAiAbility ability)
        {
            if (ability.Enemies == null)
            {
                foreach (var ally in OrderForHealing(ability.Allies))
                {
                    var targets = UsualAiAbility.Select(ally, null);
                    if (!ability.HasPlace(targets, repeatedBuffs))
                        continue;
                    var trial = await situation.RunTrial(ability.Forecast, targets);
                    if (trial.Answer.IsAllowed)
                        return trial;
                }

                return null;
            }

            var chosenAlly = OrderForHealing(ability.Allies).First();
            var classes = ability.Enemies
                .Where(enemy => ability.HasPlace(UsualAiAbility.Select(chosenAlly, enemy), repeatedBuffs))
                .GroupBy(enemy => GetRank(attackOrder, enemy)).OrderBy(group => group.Key);
            foreach (var group in classes)
            {
                AbilityTrial best = null;
                var bestShare = 0d;
                foreach (var enemy in group)
                {
                    var trial = await situation.RunTrial(ability.Forecast, UsualAiAbility.Select(chosenAlly, enemy));
                    if (!trial.Answer.IsAllowed)
                        continue;
                    var share = UsualAiHealth.GetLostShare(trial, enemy);
                    if (best != null && share <= bestShare)
                        continue;
                    best = trial;
                    bestShare = share;
                }

                if (best != null)
                    return best;
            }

            return null;
        }

        /// <summary>Способность без ударов: первая цель по порядку лечения, на которой она полезна</summary>
        private async UniTask<AbilityTrial> FindSupport(AiSituation situation, UsualAiAbility ability)
        {
            foreach (var ally in OrderForHealing(ability.Allies))
            foreach (var enemy in OrderForAttack(ability.Enemies))
            {
                var targets = UsualAiAbility.Select(ally, enemy);
                var trial = await situation.RunTrial(ability.Forecast, targets);
                if (trial.Answer.IsAllowed && IsUsefulSupport(situation, ability, targets, trial))
                    return trial;
            }

            return null;
        }

        /// <summary>
        /// Лечение — полезно без потерь, баффы — при месте, прочее — если что-то изменит: лечение здорового или мана
        /// полному не изменят ничего
        /// </summary>
        private bool IsUsefulSupport(AiSituation situation, UsualAiAbility ability, IReadOnlyList<ExamplePawn> targets,
            AbilityTrial trial)
        {
            var healed = UsualAiHealth.GetHealed(trial, situation);
            if (healed.Count > 0)
                return healed.All(row => row.IsBelowMax);
            return ability.HasBuffs ? ability.HasPlace(targets, repeatedBuffs) : UsualAiAbility.HasEffect(trial);
        }

        /// <summary>По порядку лечения, при равенстве — у кого меньше доля здоровья; выбирать не нужно — один null</summary>
        private IReadOnlyList<ExamplePawn> OrderForHealing(IEnumerable<ExamplePawn> pawns) => pawns == null
            ? new ExamplePawn[] { null }
            : pawns.OrderBy(pawn => GetRank(healOrder, pawn)).ThenBy(UsualAiHealth.GetShare).ToList();

        /// <summary>По порядку атаки; выбирать не нужно — один null</summary>
        private IReadOnlyList<ExamplePawn> OrderForAttack(IEnumerable<ExamplePawn> pawns) => pawns == null
            ? new ExamplePawn[] { null }
            : pawns.OrderBy(pawn => GetRank(attackOrder, pawn)).ToList();

        private static int GetRank(List<string> order, ExamplePawn pawn)
        {
            var index = order.IndexOf(pawn.ClassKey);
            return index < 0 ? order.Count : index;
        }

        private static string Join(List<string> classes) => classes.Count == 0 ? "нет" : string.Join(", ", classes);
    }
}
