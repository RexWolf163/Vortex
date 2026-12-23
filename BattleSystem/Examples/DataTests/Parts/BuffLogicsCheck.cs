using System.Collections.Generic;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// У баффа есть хотя бы одна логика в поведении или реакциях: без них он накладывается, но ничего не делает.
    /// </summary>
    /// <remarks>
    /// Бафф-метка без логик допустим, поэтому находка — предупреждение. Список сверки не учитывается: он решает судьбу
    /// новичка, а не действие баффа; его пустоту ловит самопроверка пресета. Она же ловит пустые слоты.
    /// </remarks>
    internal sealed class BuffLogicsCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoLogics = new("buff-without-logics", "Бафф без логик",
            FindingSeverity.Warning);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoLogics };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            foreach (var (path, preset) in run.Load<BuffPreset>(run.FindPresets(typeof(BuffPreset))))
            {
                var hasLogics = preset.Behaviour.Slots.Count > 0 || preset.Reactions.Slots.Count > 0;
                run.Add(new FindingLocation(path, 0, $"{nameof(BuffPreset)} «{preset.name}»", string.Empty),
                    preset.name, hasLogics ? BattleCheckRun.Ok : NoLogics,
                    hasLogics
                        ? null
                        : "поведение и реакции пусты: бафф наложится, но ничего не сделает. Добавьте логику; если это " +
                          "бафф-метка — подтвердите отклонение.");
            }
        }
    }
}
