using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Пробы способности: какие сочетания целей проверить и запуск одной пробы — тот же запуск, что в бою, с видом
    /// расчёта «проба». Итог не читает.
    /// </summary>
    internal static class AbilityTrialController
    {
        /// <summary>Все сочетания выбора игрока: по одной пешке на каждый вид цели</summary>
        /// <param name="selectable">Допустимые цели видов, которые выбирает игрок; пешка подходит только одному</param>
        /// <returns>
        /// Сочетания в порядке видов и пешек; без видов на выбор — одно, пустое; виду некого предложить — ни одного
        /// </returns>
        internal static IReadOnlyList<IReadOnlyList<ExamplePawn>> GetSelections(TargetsByKind selectable)
        {
            var selections = new List<IReadOnlyList<ExamplePawn>> { new ExamplePawn[0] };
            foreach (var group in selectable.Groups)
            {
                var extended = new List<IReadOnlyList<ExamplePawn>>(selections.Count * group.Pawns.Count);
                foreach (var selection in selections)
                foreach (var pawn in group.Pawns)
                    extended.Add(new List<ExamplePawn>(selection) { pawn });
                selections = extended;
            }

            return selections;
        }

        /// <summary>
        /// Запустить пробу. Вызывать, когда основа разрешает начать пробу: постановка сбрасывает слоты прошлой
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="selection">Выбранные цели</param>
        /// <param name="finished">Проба окончена; у отказа на первом шаге — ещё до возврата</param>
        internal static void Place(TraitInstance ability, IReadOnlyList<ExamplePawn> selection,
            Action<AbilityLaunch> finished)
        {
            var launch = ability.LaunchAbility(selection, selection, kind: CalculationKind.Preview);
            if (launch.IsFinished)
                finished(launch);
            else
                launch.OnFinished += finished;
        }
    }
}
