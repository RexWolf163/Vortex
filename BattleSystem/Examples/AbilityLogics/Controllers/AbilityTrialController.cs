using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Проба способности по требованию: можно ли её ставить, запуск — тот же, что в бою, — и передача итога попросившему.
    /// Признак превью не переключает, итог не хранит.
    /// </summary>
    internal static class AbilityTrialController
    {
        /// <summary>Поставить пробу; контракт — у операции шины <see cref="AbilityLogicsBus.RunTrial"/></summary>
        /// <param name="ability">Способность</param>
        /// <param name="selectedTargets">Выбранные цели</param>
        /// <param name="finished">Кому отдать итог</param>
        internal static void Run(TraitInstance ability, IReadOnlyList<ExamplePawn> selectedTargets,
            Action<AbilityTrial> finished)
        {
            var selection = PawnListCopy.Create(selectedTargets, nameof(selectedTargets));
            if (finished == null)
                throw new ArgumentNullException(nameof(finished));
            CheckAllowed(ability);

            var launch = ability.LaunchAbility(selection, selection);
            if (launch.Outcome == LaunchOutcome.Rejected)
                throw new InvalidOperationException($"{ability}: проба отклонена — {launch.ReasonKey}.");
            if (launch.IsFinished)
                Finish(launch, selection, finished);
            else
                launch.OnFinished += ended => Finish(ended, selection, finished);
        }

        /// <summary>
        /// Признак превью поднят, а предрасчёт способности актуален и отвечает «можно». Без признака запуск применил бы
        /// способность в бою
        /// </summary>
        private static void CheckAllowed(TraitInstance ability)
        {
            var forecast = AbilityForecastController.Get(ability);
            if (!ImpactWaveBus.IsPreview)
                throw new InvalidOperationException($"{ability}: проба отклонена — признак превью не поднят.");
            if (forecast is not { IsActual: true })
                throw new InvalidOperationException($"{ability}: проба отклонена — актуального предрасчёта нет.");
            if (!forecast.Answer.IsAllowed)
                throw new InvalidOperationException(
                    $"{ability}: проба отклонена — применить нельзя, причина «{forecast.Answer.ReasonKey}».");
        }

        /// <summary>
        /// Отмена приходит и при выходе из боя, поэтому о ней сообщают на любом этапе; итог — только в «бою». Оборванная
        /// проба уводит бой в «Отказ»: так же сорвался бы и боевой запуск
        /// </summary>
        private static void Finish(AbilityLaunch launch, IReadOnlyList<ExamplePawn> selection,
            Action<AbilityTrial> finished)
        {
            var entry = $"проба {launch.Ability}";
            if (launch.Outcome == LaunchOutcome.Cancelled)
                BattleEntryController.RunAtAnyState(entry, () => finished(null));
            else
                BattleEntryController.Run(entry, () => finished(TrialResultController.Read(launch, selection)));
        }
    }
}
