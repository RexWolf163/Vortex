using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Один пересчёт предрасчётов ходящей пешки: её способности, готовые черновики и способность, чьи пробы идут сейчас.
    /// </summary>
    /// <remarks>
    /// Черновики и пробы пишет исполнитель пересчёта; признак «отброшен» — только контроллер предрасчёта. Черновики идут в
    /// порядке способностей: следующая к расчёту — под номером, равным числу готовых.
    /// </remarks>
    internal sealed class ForecastRun
    {
        /// <summary>Пересчёт, в котором ещё ничего не посчитано</summary>
        /// <param name="hero">Ходящая пешка</param>
        /// <param name="abilities">Её способности в порядке черт</param>
        /// <exception cref="ArgumentNullException">Нет пешки или списка</exception>
        internal ForecastRun(ExamplePawn hero, IReadOnlyList<TraitInstance> abilities)
        {
            Hero = hero ?? throw new ArgumentNullException(nameof(hero));
            Abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));
        }

        /// <summary>Ходящая пешка</summary>
        internal ExamplePawn Hero { get; }

        /// <summary>Её способности в порядке черт</summary>
        internal IReadOnlyList<TraitInstance> Abilities { get; }

        /// <summary>Готовые черновики в порядке способностей</summary>
        internal List<ForecastDraft> Drafts { get; } = new();

        /// <summary>Способность, чьи пробы идут: ответ запроса «можно», проб ещё нет; null — идёт запрос</summary>
        internal ForecastDraft Requested { get; set; }

        /// <summary>Сочетания целей для проб этой способности</summary>
        internal IReadOnlyList<IReadOnlyList<ExamplePawn>> Selections { get; set; }

        /// <summary>Готовые пробы этой способности в порядке сочетаний</summary>
        internal List<AbilityTrial> Trials { get; } = new();

        /// <summary>Пересчёт больше не нужен: начатая волна доиграет, её итог не читают</summary>
        internal bool IsDropped { get; set; }
    }
}
