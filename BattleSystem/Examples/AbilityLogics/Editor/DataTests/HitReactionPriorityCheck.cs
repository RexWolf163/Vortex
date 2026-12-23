using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Editor.DataTests
{
    /// <summary>
    /// Приоритет реакций на удар в пресетах способностей и баффов: реакция, которая меняет урон, обязана ответить раньше
    /// «итога удара». Иначе сводка, вампиризм и предрасчёт получат число, с которым здоровье разойдётся.
    /// </summary>
    /// <remarks>
    /// Меняет реакция урон или только читает итог, по пресету не узнать, поэтому находка — предупреждение: читать итог
    /// положено как раз ниже него. Реакция без видов кадра отвечает на любой кадр, значит, и на удар. Список сверки
    /// баффа не обходит: там стратегии совмещения. Только читает.
    /// </remarks>
    public sealed class HitReactionPriorityCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-hit-reaction-priority";

        private const string CategoryOk = "ok";
        private const string CategoryLate = "after-summary";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryLate, "Реакция отвечает не раньше итога удара", FindingSeverity.Warning),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Hit Reaction Priority";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var scanned = Scan<AbilityPreset>(findings, settings, progress, preset => preset.Reactions) +
                          Scan<BuffPreset>(findings, settings, progress, preset => preset.Reactions);
            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, 0);
        }

        /// <summary>Находки по реакциям на удар во всех пресетах типа; возвращает число пресетов</summary>
        private static int Scan<T>(List<CheckFinding> findings, DataTestsSettings settings, ICheckProgress progress,
            Func<T, SlotList> getReactions) where T : UnityEngine.ScriptableObject
        {
            var paths = PresetFiles.Collect<T>(settings);
            var index = 0;
            foreach (var path in paths)
            {
                if (progress.Report(path, (float)index++ / paths.Count))
                    throw new OperationCanceledException();

                var preset = AssetDatabase.LoadAssetAtPath<T>(path);
                CheckReactions(findings, getReactions(preset).Slots, path, $"{typeof(T).Name} «{preset.name}»");
            }

            return paths.Count;
        }

        private static void CheckReactions(List<CheckFinding> findings, IReadOnlyList<SlotLogic> reactions, string path,
            string owner)
        {
            for (var i = 0; i < reactions.Count; i++)
            {
                if (reactions[i] is not TraitReaction reaction || reaction is HitResult || !AnswersHit(reaction))
                    continue;
                var typeName = reaction.GetType().Name;
                var isLate = reaction.Priority <= HitResult.SummaryPriority;
                // Тип входит в ключ находки: иначе подтверждённое отклонение скрыло бы другую реакцию в том же слоте
                findings.Add(new CheckFinding(
                    new FindingLocation(path, 0, owner, $"{nameof(AbilityPreset.Reactions)}[{i}]",
                        $"{owner}|{typeName}"), typeName, null, isLate ? CategoryLate : CategoryOk,
                    isLate
                        ? $"{typeName}: приоритет {reaction.Priority}, а итог удара записан на " +
                          $"{HitResult.SummaryPriority}. Меняет урон — поставьте больше; только читает итог — " +
                          "подтвердите отклонение."
                        : null));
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

        [MenuItem(DataTestsMenu.Root + "Battle Hit Reaction Priority", false, DataTestsMenu.ChecksPriority + 64)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<HitReactionPriorityCheck>();
    }
}
