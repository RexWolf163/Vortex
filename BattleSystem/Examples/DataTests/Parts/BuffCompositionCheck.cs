using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Состав баффов: правила сочетания логик спрашивает у пакета баффов, каждое нарушение — отдельная находка.
    /// </summary>
    /// <remarks>
    /// Настройку логик по одной, объявление полей и роли списков проверяет самопроверка пресета.
    /// </remarks>
    internal sealed class BuffCompositionCheck : IBattleCheckPart
    {
        private static readonly FindingCategory Violation = new("buff-composition", "Бафф собран неверно",
            FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { Violation };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            foreach (var (path, preset) in run.Load<BuffPreset>(run.FindPresets(typeof(BuffPreset))))
                CheckBuff(run, preset, path);
        }

        /// <summary>Находки одного баффа; ничего не нашлось — одна «OK»</summary>
        private static void CheckBuff(BattleCheckRun run, BuffPreset preset, string path)
        {
            var owner = $"{nameof(BuffPreset)} «{preset.name}»";
            var violations = BuffCompositionController.FindViolations(preset.Behaviour.Slots, preset.Reactions.Slots,
                preset.NewcomerCheck.Slots, preset.FieldDeclarations);
            foreach (var violation in violations)
                // Текст входит в ключ находки: иначе подтверждённое нарушение скрыло бы остальные нарушения баффа
                run.Add(new FindingLocation(path, 0, owner, string.Empty, $"{owner}|{violation}"), preset.name,
                    Violation, violation);

            if (violations.Count == 0)
                run.Add(new FindingLocation(path, 0, owner, string.Empty), preset.name, BattleCheckRun.Ok);
        }
    }
}
