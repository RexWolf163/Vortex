using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Приоритет реакций на удар в пресетах способностей и баффов: реакция, которая меняет урон, обязана ответить раньше
    /// «итога удара». Иначе сводка, вампиризм и предрасчёт получат число, с которым здоровье разойдётся.
    /// </summary>
    /// <remarks>
    /// Меняет реакция урон или только читает итог, по пресету не узнать, поэтому находка — предупреждение: читать итог
    /// положено как раз ниже него. Реакция без видов кадра отвечает на любой кадр, значит, и на удар. Список сверки
    /// баффа не обходит: там стратегии совмещения.
    /// </remarks>
    internal sealed class HitReactionPriorityCheck : IBattleCheckPart
    {
        private static readonly FindingCategory AfterSummary = new("after-summary",
            "Реакция отвечает не раньше итога удара", FindingSeverity.Warning);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { AfterSummary };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            foreach (var (path, preset) in run.Load<AbilityPreset>(run.FindPresets(typeof(AbilityPreset))))
                CheckReactions(run, preset.Reactions.Slots, path, $"{nameof(AbilityPreset)} «{preset.name}»");
            foreach (var (path, preset) in run.Load<BuffPreset>(run.FindPresets(typeof(BuffPreset))))
                CheckReactions(run, preset.Reactions.Slots, path, $"{nameof(BuffPreset)} «{preset.name}»");
        }

        private static void CheckReactions(BattleCheckRun run, IReadOnlyList<SlotLogic> reactions, string path,
            string owner)
        {
            for (var i = 0; i < reactions.Count; i++)
            {
                if (reactions[i] is not TraitReaction reaction || reaction is HitResult || !AnswersHit(reaction))
                    continue;
                var typeName = reaction.GetType().Name;
                var isLate = reaction.Priority <= HitResult.SummaryPriority;
                // Тип входит в ключ находки: иначе подтверждённое отклонение скрыло бы другую реакцию в том же слоте
                run.Add(
                    new FindingLocation(path, 0, owner, $"{nameof(AbilityPreset.Reactions)}[{i}]",
                        $"{owner}|{typeName}"), typeName, isLate ? AfterSummary : BattleCheckRun.Ok,
                    isLate
                        ? $"{typeName}: приоритет {reaction.Priority}, а итог удара записан на " +
                          $"{HitResult.SummaryPriority}. Меняет урон — поставьте больше; только читает итог — " +
                          "подтвердите отклонение."
                        : null);
            }
        }

        private static bool AnswersHit(TraitReaction reaction)
        {
            if (reaction.FrameKinds.Count == 0)
                return true;
            foreach (var kind in reaction.FrameKinds)
                if (kind == ExampleCallKinds.Hit)
                    return true;
            return false;
        }
    }
}
