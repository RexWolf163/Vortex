using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Проба по наведению: что и по кому пробуют и чем это кончится. Пишет только контроллер пробы
    /// </summary>
    internal sealed class PlayerTrial
    {
        /// <param name="ability">Способность</param>
        /// <param name="targets">Цели; пусто — способность их не выбирает</param>
        internal PlayerTrial(TraitInstance ability, IReadOnlyList<ExamplePawn> targets)
        {
            Ability = ability;
            Targets = targets;
        }

        /// <summary>Способность</summary>
        internal TraitInstance Ability { get; }

        /// <summary>Цели, с которыми её пробуют</summary>
        internal IReadOnlyList<ExamplePawn> Targets { get; }

        /// <summary>Признак превью поднят этой пробой и ещё не опущен</summary>
        internal bool IsRaised { get; set; }

        /// <summary>Итоги изменившихся пешек; проба ещё не посчитана — <c>null</c></summary>
        internal IReadOnlyList<PawnOutcome> Outcomes { get; set; }
    }
}
