using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// У способности есть чем ограничить применения: цена маной, здоровьем или предметом либо число применений за ход.
    /// Предела действий за ход в игре нет, и способность без ограничения ИИ применял бы бесконечно.
    /// </summary>
    /// <remarks>
    /// Ограничивает любая цена, кроме доли здоровья: та округляется вниз и при малом здоровье становится нулём. Скидки к
    /// цене от черт и баффов не учитываются.
    /// </remarks>
    internal sealed class AbilityLimitCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoLimit = new("ability-no-limit",
            "Способность без ограничения применений", FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoLimit };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            foreach (var (path, ability) in run.Load<AbilityPreset>(run.FindPresets(typeof(AbilityPreset))))
            {
                var hasLimit = ability.Behaviour.Slots.Any(logic => logic is AbilityPrice and not HealthSharePrice);
                run.Add(new FindingLocation(path, 0, $"{nameof(AbilityPreset)} «{ability.name}»", "behaviour"),
                    ability.name, hasLimit ? BattleCheckRun.Ok : NoLimit,
                    hasLimit
                        ? null
                        : "нет ни цены маной, здоровьем или предметом, ни числа применений за ход: ход ИИ с ней " +
                          "может не кончиться. Цена долей здоровья не в счёт — при малом здоровье она нулевая");
            }
        }
    }
}
