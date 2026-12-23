using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Порядок работ пересчёта: способность за способностью — отказ без волны, запрос, затем её пробы. Единственный, кто
    /// ставит следующую волну пересчёта, — всегда из завершения прошлой. Предрасчёты не пишет: итог отдаёт обратным
    /// вызовом.
    /// </summary>
    /// <remarks>
    /// Каждое завершение сначала проверяет, нужен ли ещё пересчёт: свою начатую волну пакет не отменяет, и у отброшенного
    /// она доигрывает вхолостую. Боевая волна отменяет и запрос, и пробу — пересчёт прерван. Исключение в завершении
    /// уводит бой в «Отказ».
    /// </remarks>
    internal static class ForecastRunController
    {
        /// <summary>Начать или продолжить пересчёт до следующей волны</summary>
        /// <param name="run">Пересчёт</param>
        /// <param name="ended">
        /// Пересчёт окончен: «да» — черновики готовы у всех способностей, «нет» — его прервала боевая волна или завершение
        /// хода. Последнее действие: после вызова пересчёт не трогают. У отброшенного не вызывается
        /// </param>
        internal static void Continue(ForecastRun run, Action<ForecastRun, bool> ended)
        {
            while (run.Drafts.Count < run.Abilities.Count)
            {
                var ability = run.Abilities[run.Drafts.Count];
                var refusal = ForecastRequestController.FindRefusal(ability, out var targets, out var selectable);
                if (refusal == null)
                {
                    PlaceWave(run, ended, () => ForecastRequestController.Place(ability, targets, action =>
                        Resume(run, $"запрос {ability}",
                            () => AcceptRequest(run, ability, selectable, action, ended))));
                    return;
                }

                run.Drafts.Add(refusal);
            }

            ended(run, true);
        }

        /// <summary>
        /// Пересчёт ещё нужен и возможен: боевая волна не стоит в очереди — игрок вправе запустить способность посреди
        /// пересчёта, и основа волну предрасчёта отклонила бы; ход не завершается — выбирать способность уже не будут
        /// </summary>
        internal static bool CanContinue => PreviewController.CanStart && !BattleBus.CurrentTurn.IsEnding;

        /// <summary>Поставить волну, если пересчёт ещё нужен; нет — он прерван</summary>
        private static void PlaceWave(ForecastRun run, Action<ForecastRun, bool> ended, Action place)
        {
            if (CanContinue)
                place();
            else
                ended(run, false);
        }

        private static void AcceptRequest(ForecastRun run, TraitInstance ability, TargetsByKind selectable,
            BattleAction action, Action<ForecastRun, bool> ended)
        {
            // Сорванное действие бывает и отменённым: срыв важнее, его причину сообщит чтение
            if (action.IsCancelled && !action.IsBroken)
            {
                ended(run, false);
                return;
            }

            var draft = ForecastRequestController.Read(ability, selectable, action);
            if (!draft.Answer.IsAllowed)
            {
                run.Drafts.Add(draft);
                Continue(run, ended);
                return;
            }

            run.Requested = draft;
            run.Selections = AbilityTrialController.GetSelections(draft.SelectableTargets);
            run.Trials.Clear();
            ContinueTrials(run, ended);
        }

        private static void ContinueTrials(ForecastRun run, Action<ForecastRun, bool> ended)
        {
            if (run.Trials.Count == run.Selections.Count)
            {
                run.Drafts.Add(run.Requested.WithTrials(run.Trials));
                run.Requested = null;
                Continue(run, ended);
                return;
            }

            var ability = run.Requested.Ability;
            PlaceWave(run, ended, () => AbilityTrialController.Place(ability, run.Selections[run.Trials.Count],
                launch => Resume(run, $"проба {ability}", () => AcceptTrial(run, launch, ended))));
        }

        private static void AcceptTrial(ForecastRun run, AbilityLaunch launch, Action<ForecastRun, bool> ended)
        {
            if (launch.Outcome == LaunchOutcome.Cancelled)
            {
                ended(run, false);
                return;
            }

            if (launch.Outcome != LaunchOutcome.Completed || launch.Action == null)
                throw new InvalidOperationException(
                    $"{launch.Ability}: проба кончилась исходом «{launch.Outcome}» {launch.ReasonKey} — итога нет.");

            run.Trials.Add(TrialResultController.Read(launch, run.Selections[run.Trials.Count]));
            ContinueTrials(run, ended);
        }

        private static void Resume(ForecastRun run, string entry, Action work)
        {
            if (!run.IsDropped)
                BattleEntryController.Run($"предрасчёт, {entry}", work);
        }
    }
}
