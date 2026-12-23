using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// План применения: предрасчёт с оплатой → удары → поддержка → завершение. После ответа «нельзя» — сразу конец.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Шаг, для которого в способности нет логик или не осталось целей, пропускается. Смерть владельца применение не
    /// обрывает.</item>
    /// <item>Цели определяются один раз, перед первым шагом; случайные добавляются после ответа «можно». Дальше
    /// они только едут в данных шагов — вместе с долями случайных видов из пробы и сводкой ударов.</item>
    /// <item>Удар ставится по живым на этот момент целям. Поддержка — по целям своих логик; логика без вида цели действует
    /// на владельца. Предрасчёт и завершение ставятся на владельца.</item>
    /// <item>Ответ план читает из журнала, статуса корня не проверяет: если корень действия оборвал предел волны, план
    /// больше не спрашивают — запуск оборван. Поэтому удар после «можно» без кадра «оплата» не ставится.</item>
    /// <item>После ответа «нельзя» запуск кончается обычным завершением, без потерь и без ударов: по исходу запуска его не
    /// отличить от применения. Поэтому запускать стоит способность, у которой свежий предрасчёт отвечает «можно».</item>
    /// <item>Имя поля заморожено: на нём держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class AbilityLaunchPlan : LaunchPlanStrategy
    {
        /// <summary>Больше шагов у применения не бывает: предрасчёт, удары, поддержка и завершение</summary>
        internal const int MaxSteps = MaxHits + 3;

        /// <summary>Наименьшее число ударов</summary>
        internal const int MinHits = 1;

        /// <summary>Наибольшее число ударов</summary>
        internal const int MaxHits = 60;

        [SerializeField, Range(MinHits, MaxHits), Tooltip("Сколько раз ударит способность; у способности без логик удара " +
                                                          "не действует. От 1 до 60.")]
        private int hits = MinHits;

        /// <summary>Сколько раз ударит способность</summary>
        internal int HitCount => hits;

        /// <summary>Описание плана с текущим числом ударов</summary>
        public override string Description => $"Предрасчёт и оплата, ударов — {hits}, поддержка, завершение.";

        /// <summary>Следующий шаг применения</summary>
        /// <param name="launch">Чтение запуска</param>
        /// <exception cref="ArgumentException">Переданы не те цели, которые нужны способности</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, или в журнале прошлого шага нет нужных записей либо есть чужие
        /// </exception>
        protected override LaunchStep Next(LaunchContext launch)
        {
            var ability = launch.Ability;
            var hero = AbilitySlotsController.GetOwner(ability);
            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            if (launch.PreviousRoot == null)
                return LaunchStep.Step(ExampleCallKinds.AbilityForecast, new[] { hero },
                    ForecastData.Launch(TargetsController.Resolve(hero, kinds, launch.SelectedTargets)));

            var previous = launch.PreviousRoot.Metadata;
            switch (previous.CallKind)
            {
                case ExampleCallKinds.AbilityForecast:
                    var answer = AvailabilityController.FindAnswer(previous) ?? throw new InvalidOperationException(
                        $"{ability}: волна не дала ответа о доступности — в способности нет «итога доступности».");
                    if (!answer.IsAllowed)
                        return LaunchStep.End();
                    var random = RandomTargetsJournal.ReadTargets(previous, ability, kinds);
                    var shares = RandomTargetsJournal.ReadShares(previous, ability);
                    var groups = new List<TargetGroup>(
                        AbilityJournal.GetPlacementData<ForecastData>(previous).Targets.Groups);
                    groups.AddRange(random);
                    return HitOrLater(ability, hero, 1, new TargetsByKind(groups), shares, new HitSummaryRow[0]);
                case ExampleCallKinds.Hit:
                    HitContributionController.CheckAuthors(previous, ability);
                    var hit = AbilityJournal.GetPlacementData<StepData>(previous);
                    var summary = new List<HitSummaryRow>(hit.Summary);
                    summary.AddRange(HitSummaryController.ReadRows(previous, ability, hit.HitNumber));
                    return HitOrLater(ability, hero, hit.HitNumber + 1, hit.Targets, hit.RandomShares, summary);
                case ExampleCallKinds.AbilitySupport:
                    var support = AbilityJournal.GetPlacementData<StepData>(previous);
                    return FinishOrEnd(ability, hero, support);
                case ExampleCallKinds.AbilityFinish:
                    return LaunchStep.End();
                default:
                    throw new InvalidOperationException($"{ability}: план не ставил шаг «{previous.CallKind}».");
            }
        }

        private LaunchStep HitOrLater(TraitInstance ability, ExamplePawn hero, int number, TargetsByKind targets,
            IReadOnlyList<RandomShare> shares, IReadOnlyList<HitSummaryRow> summary)
        {
            if (number <= hits)
            {
                var struck = new List<ExamplePawn>();
                foreach (var hit in AbilitySlotsController.GetComposition(ability).Hits)
                    TargetsController.AddMissing(struck, HitController.GetStruck(hit.Hit, targets));
                if (struck.Count > 0)
                    return LaunchStep.Step(ExampleCallKinds.Hit, struck,
                        StepData.Hit(number, targets, shares, summary));
            }

            var supported = new List<ExamplePawn>();
            foreach (var logic in AbilitySlotsController.GetLogics(ability, ExampleCallKinds.AbilitySupport))
                TargetsController.AddMissing(supported,
                    logic is ITargetKindUser user ? TargetsController.GetPawns(targets, user) : new[] { hero });
            var data = StepData.AfterHits(targets, shares, summary);
            return supported.Count > 0
                ? LaunchStep.Step(ExampleCallKinds.AbilitySupport, supported, data)
                : FinishOrEnd(ability, hero, data);
        }

        private static LaunchStep FinishOrEnd(TraitInstance ability, ExamplePawn hero, StepData data) =>
            AbilitySlotsController.GetLogics(ability, ExampleCallKinds.AbilityFinish).Count > 0
                ? LaunchStep.Step(ExampleCallKinds.AbilityFinish, new[] { hero }, data)
                : LaunchStep.End();

        /// <summary>Число ударов допустимо</summary>
        /// <param name="value">Число ударов</param>
        internal static bool IsValidHits(int value) => value >= MinHits && value <= MaxHits;
    }
}
