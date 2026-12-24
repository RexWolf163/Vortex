using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Чтение завершённой пробы: ответ, итоги пешек, события с шансом и доли из журналов её кадров.
    /// Ничего не ставит и не пишет.
    /// </summary>
    internal static class TrialResultController
    {
        /// <summary>
        /// Итог пробы. Читать в её событии «окончен», пока признак превью поднят: опустили — изменения уже не видны
        /// </summary>
        /// <param name="launch">Оконченная проба; отменённую не читают</param>
        /// <param name="selection">Цели, с которыми её запускали</param>
        /// <exception cref="InvalidOperationException">
        /// Проба оборвана, не дала ответа о доступности, или снятое ударом здоровье не сошлось с записью об уроне
        /// </exception>
        internal static AbilityTrial Read(AbilityLaunch launch, IReadOnlyList<ExamplePawn> selection)
        {
            if (launch.Outcome != LaunchOutcome.Completed || launch.Action == null)
                throw new InvalidOperationException(
                    $"{launch.Ability}: проба кончилась исходом «{launch.Outcome}» — итога нет, причина в логе выше.");

            var forecast = launch.Action.FirstRoot.Metadata;
            var answer = AvailabilityController.FindAnswer(forecast) ?? throw new InvalidOperationException(
                $"{launch.Ability}: проба не дала ответа о доступности.");
            if (!answer.IsAllowed)
                return new AbilityTrial(launch.Ability, answer, selection, new PawnOutcome[0], new ChanceEvent[0],
                    new RandomShare[0]);

            var events = new List<ChanceEvent>();
            foreach (var log in launch.Action.RootLogs)
            foreach (var frame in log.Frames)
            {
                HitSummaryController.CheckDealt(frame);
                foreach (var found in AbilityJournal.Read<ChanceEvent>((CallMetadata)frame.Metadata,
                             ExampleJournalTags.ChanceEvent))
                    Merge(events, found);
            }

            return new AbilityTrial(launch.Ability, answer, selection, GetOutcomes(), events,
                RandomTargetsJournal.ReadShares(forecast, launch.Ability));
        }

        private static void Merge(List<ChanceEvent> events, ChanceEvent found)
        {
            var index = events.FindIndex(known => ReferenceEquals(known.Target, found.Target) &&
                                                  string.Equals(known.Indicator, found.Indicator,
                                                      StringComparison.Ordinal) &&
                                                  string.Equals(known.BuffId, found.BuffId, StringComparison.Ordinal));
            if (index < 0)
                events.Add(found);
            else if (found.Chance > events[index].Chance)
                events[index] = found;
        }

        /// <summary>
        /// Изменившиеся пешки в порядке состава боя: ожидаемое против настоящего. Изгнанных нет — в расчёте они не
        /// участвуют
        /// </summary>
        private static List<PawnOutcome> GetOutcomes()
        {
            var outcomes = new List<PawnOutcome>();
            foreach (var entry in BattleBus.Data.Index.All)
            {
                if (entry.IsExiled)
                    continue;
                var pawn = entry.Pawn;
                var health = pawn.GetParameter(ExampleParameterKeys.Hp).Value;
                var mana = pawn.GetParameter(ExampleParameterKeys.Mana).Value;
                var healthChange = health.Value - health.RealValue;
                var manaChange = mana.Value - mana.RealValue;
                var isKilled = !pawn.IsReallyDead() && pawn.IsDead();
                if (healthChange != 0 || manaChange != 0 || isKilled)
                    outcomes.Add(new PawnOutcome(pawn, healthChange, manaChange, isKilled));
            }

            return outcomes;
        }
    }
}
