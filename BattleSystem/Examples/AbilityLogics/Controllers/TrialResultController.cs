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
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Чтение завершённой пробы: ответ, итоги пешек из слотов превью, события с шансом и доли из журналов её кадров.
    /// Ничего не ставит и не пишет.
    /// </summary>
    internal static class TrialResultController
    {
        /// <summary>Итог пробы. Читать до постановки следующей пробы и вне области превью</summary>
        /// <param name="launch">Проба, оконченная штатно, с действием</param>
        /// <param name="selection">Цели, с которыми её запускали</param>
        /// <exception cref="InvalidOperationException">
        /// Проба не дала ответа о доступности, или снятое ударом здоровье не сошлось с записью об уроне
        /// </exception>
        internal static AbilityTrial Read(AbilityLaunch launch, IReadOnlyList<ExamplePawn> selection)
        {
            var forecast = launch.Action.FirstRoot.Metadata;
            var answer = AvailabilityController.FindAnswer(forecast) ?? throw new InvalidOperationException(
                $"{launch.Ability}: проба не дала ответа о доступности.");
            if (!answer.IsAllowed)
                return new AbilityTrial(answer, selection, new PawnOutcome[0], new ChanceEvent[0], new RandomShare[0]);

            var events = new List<ChanceEvent>();
            foreach (var log in launch.Action.PreviewLogs)
            foreach (var frame in log.Frames)
            {
                HitSummaryController.CheckDealt(frame);
                foreach (var found in AbilityJournal.Read<ChanceEvent>((CallMetadata)frame.Metadata,
                             ExampleJournalTags.ChanceEvent))
                    Merge(events, found);
            }

            return new AbilityTrial(answer, selection, GetOutcomes(), events,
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
        /// Изменившиеся пешки в порядке состава боя. Изгнанных нет: перед пробой слоты им не сбрасывают, там старые числа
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
                var healthBefore = health.Value;
                var manaBefore = mana.Value;
                var wasDead = pawn.IsDead();

                using (ImpactWaveBus.OpenPreview())
                {
                    var healthChange = health.Value - healthBefore;
                    var manaChange = mana.Value - manaBefore;
                    var isKilled = !wasDead && pawn.IsDead();
                    if (healthChange != 0 || manaChange != 0 || isKilled)
                        outcomes.Add(new PawnOutcome(pawn, healthChange, manaChange, isKilled));
                }
            }

            return outcomes;
        }
    }
}
