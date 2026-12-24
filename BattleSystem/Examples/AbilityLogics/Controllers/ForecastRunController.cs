using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Порядок работ пересчёта: способность за способностью — отказ без волны или запрос. Единственный, кто ставит
    /// следующую волну пересчёта, — всегда из завершения прошлой. Предрасчёты не пишет: итог отдаёт обратным вызовом.
    /// </summary>
    /// <remarks>
    /// Каждое завершение сначала проверяет, нужен ли ещё пересчёт: свою начатую волну пакет не отменяет, и у отброшенного
    /// она доигрывает вхолостую. Боевой запуск волну запроса не отменяет: он встаёт за ней в очередь, и пересчёт
    /// отбрасывает начало его расчёта. Исключение в завершении уводит бой в «Отказ».
    /// </remarks>
    internal static class ForecastRunController
    {
        /// <summary>
        /// Пересчёт ещё нужен и возможен: ход не завершается — выбирать способность уже не будут; признак превью опущен —
        /// под ним запрос увидел бы ожидаемые значения вместо настоящих
        /// </summary>
        internal static bool CanContinue => !ImpactWaveBus.IsPreview && !BattleBus.CurrentTurn.IsEnding;

        /// <summary>Начать или продолжить пересчёт до следующей волны</summary>
        /// <param name="run">Пересчёт</param>
        /// <param name="ended">
        /// Пересчёт окончен: «да» — черновики готовы у всех способностей, «нет» — его прервало завершение хода или поднятый
        /// признак превью. Последнее действие: после вызова пересчёт не трогают. У отброшенного не вызывается
        /// </param>
        internal static void Continue(ForecastRun run, Action<ForecastRun, bool> ended)
        {
            while (run.Drafts.Count < run.Abilities.Count)
            {
                var ability = run.Abilities[run.Drafts.Count];
                var refusal = ForecastRequestController.FindRefusal(ability, out var targets, out var selectable);
                if (refusal != null)
                {
                    run.Drafts.Add(refusal);
                    continue;
                }

                if (!CanContinue)
                {
                    ended(run, false);
                    return;
                }

                ForecastRequestController.Place(ability, targets, action => Resume(run, $"запрос {ability}", () =>
                {
                    run.Drafts.Add(ForecastRequestController.Read(ability, selectable, action));
                    Continue(run, ended);
                }));
                return;
            }

            ended(run, true);
        }

        private static void Resume(ForecastRun run, string entry, Action work)
        {
            if (!run.IsDropped)
                BattleEntryController.Run($"предрасчёт, {entry}", work);
        }
    }
}
