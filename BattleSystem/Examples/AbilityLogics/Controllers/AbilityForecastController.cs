using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Предрасчёты ходящей пешки: когда пересчитать, когда они устарели, запись готовых и события шины. Единственный, кто
    /// меняет реестр, план пересчёта и решает, какой пересчёт текущий. Как считать, знает исполнитель пересчёта.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Все причины — начало хода, конец запуска, изгнание, прерванный пересчёт — только планируют. Старт — на кадре,
    /// когда ImpactWave второй кадр подряд свободен, а признак превью опущен: на простое бой применяет изгнания,
    /// определяет исход и пишет снимок, а первый свободный кадр — у шага очереди ходов, запланированного на простое.
    /// Предрасчёт поэтому не считается по состоянию, которое сейчас сменится. Заявка конца хода пересчёт прерывает:
    /// начатая волна доигрывает, следующей и нового плана нет, готовые предрасчёты остаются до конца хода.</item>
    /// <item>Причина пересчёта — всегда событие; простой — только условие старта. Поэтому волны самого пересчёта нового
    /// пересчёта не вызывают.</item>
    /// <item>Чтение отвечает только по реестру: этап боя и чей сейчас ход не проверяет.</item>
    /// </list>
    /// </remarks>
    internal static class AbilityForecastController
    {
        /// <summary>Сколько кадров подряд ImpactWave должен быть свободен перед пересчётом</summary>
        private const int FreeFramesBeforeStart = 2;

        private static readonly AbilityForecastRegistry Registry = new();

        /// <summary>План пересчёта; null — не запланирован</summary>
        private static CancellationTokenSource _plan;

        /// <summary>Текущий пересчёт; null — не идёт</summary>
        private static ForecastRun _run;

        /// <summary>Предрасчёт способности</summary>
        /// <param name="ability">Способность</param>
        /// <returns>Предрасчёт; null — в реестре его нет</returns>
        /// <exception cref="ArgumentNullException">Нет способности</exception>
        internal static AbilityForecast Get(TraitInstance ability)
        {
            if (ability == null)
                throw new ArgumentNullException(nameof(ability));
            return Registry.ByAbility.TryGetValue(ability, out var forecast) ? forecast : null;
        }

        /// <summary>Предрасчёты способностей пешки в порядке её черт</summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Новый список; пустой — предрасчётов у пешки нет</returns>
        /// <exception cref="ArgumentNullException">Нет пешки</exception>
        internal static IReadOnlyList<AbilityForecast> GetAll(ExamplePawn pawn)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn));
            var forecasts = new List<AbilityForecast>();
            foreach (var entry in pawn.Carriers)
                if (entry.Carrier is TraitInstance trait && Registry.ByAbility.TryGetValue(trait, out var forecast))
                    forecasts.Add(forecast);
            return new ReadOnlyCollection<AbilityForecast>(forecasts);
        }

        /// <summary>Забыть всё без событий: вход в «бой» и выход из него, старт сессии</summary>
        internal static void Reset()
        {
            Stop();
            Registry.Clear();
        }

        /// <summary>
        /// Запланировать пересчёт; уже запланирован, сейчас не «управление» или ход завершается — ничего. Текущий
        /// пересчёт отбрасывается: план и пересчёт вместе не бывают
        /// </summary>
        internal static void Plan()
        {
            if (_plan != null || BattleBus.Data.State != BattleState.Battle || !IsChoosing(BattleBus.CurrentTurn))
                return;
            DropRun();
            _plan = new CancellationTokenSource();
            RunPlan(_plan).Forget();
        }

        /// <summary>
        /// Предрасчёты больше не верны: снять план, отбросить пересчёт, пометить предрасчёты и разослать «устарели», если
        /// они были актуальны. Актуальные — всегда одной пешки, ходящей: её называет владелец помеченных
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Подписчик «устарели» бросил исключение: «Отказ» ставит вызывающий — рассылка боя или вход пакета
        /// </exception>
        internal static void Outdate()
        {
            Stop();
            ExamplePawn pawn = null;
            foreach (var forecast in Registry.ByAbility.Values)
            {
                if (!forecast.IsActual)
                    continue;
                forecast.SetOutdated();
                pawn = AbilitySlotsController.GetOwner(forecast.Ability);
            }

            if (pawn == null)
                return;
            var exception = AbilityLogicsBus.NotifyOutdated(pawn);
            if (exception != null)
                throw new InvalidOperationException("Подписчик события «предрасчёты устарели» бросил исключение.",
                    exception);
        }

        private static void Stop()
        {
            _plan?.Cancel();
            _plan?.Dispose();
            _plan = null;
            DropRun();
        }

        private static void DropRun()
        {
            if (_run != null)
                _run.IsDropped = true;
            _run = null;
        }

        private static async UniTaskVoid RunPlan(CancellationTokenSource plan)
        {
            var token = plan.Token;
            var freeFrames = 0;
            while (freeFrames < FreeFramesBeforeStart)
            {
                if (await UniTask.NextFrame(token).SuppressCancellationThrow())
                    return;
                freeFrames = !ImpactWaveBus.IsBusy && !ImpactWaveBus.IsPreview ? freeFrames + 1 : 0;
            }

            _plan = null;
            plan.Dispose();
            BattleEntryController.Run("предрасчёт, начало", Start);
        }

        /// <summary>Начать пересчёт, если он ещё нужен; нет — план просто снят: следующий ход запланирует новый</summary>
        private static void Start()
        {
            var turn = BattleBus.CurrentTurn;
            if (!IsChoosing(turn) || turn.Pawn.IsDead() || LaunchWatchController.HasRunning ||
                BattleBus.Data.Index.GetByPawn(turn.Pawn).IsExiled)
                return;

            _run = new ForecastRun(turn.Pawn, AbilitySlotsController.GetAbilities(turn.Pawn));
            ForecastRunController.Continue(_run, OnRunEnded);
        }

        /// <summary>
        /// Пересчёт окончен. Прерван или признак превью подняли к его концу — итог не записывать и считать заново. Ход
        /// завершается — тоже не записывать, а нового плана не будет. Боевой запуск, который ждёт в очереди за последней
        /// волной, отсюда не виден: итог запишется, а начало расчёта запуска пометит его устаревшим
        /// </summary>
        private static void OnRunEnded(ForecastRun run, bool isReady)
        {
            _run = null;
            if (!isReady || !ForecastRunController.CanContinue)
            {
                Plan();
                return;
            }

            foreach (var draft in run.Drafts)
                Registry.SetResult(draft);
            RemoveGone(run);

            // Последнее действие: распорядитель хода вправе сразу запустить способность или закончить ход
            var exception = AbilityLogicsBus.NotifyUpdated(run.Hero);
            if (exception != null)
                throw new InvalidOperationException("Подписчик события «предрасчёты пересчитаны» бросил исключение.",
                    exception);
        }

        /// <summary>Ходящая ещё выбирает действие: ход — «управление» и не завершается</summary>
        private static bool IsChoosing(ICurrentTurn turn) => turn.Kind == TurnKind.Control && !turn.IsEnding;

        /// <summary>Убрать предрасчёты способностей, которых у пешки больше нет</summary>
        private static void RemoveGone(ForecastRun run)
        {
            var gone = new List<TraitInstance>();
            foreach (var ability in Registry.ByAbility.Keys)
                if (ReferenceEquals(ability.Owner, run.Hero) && !Contains(run.Abilities, ability))
                    gone.Add(ability);
            foreach (var ability in gone)
                Registry.Remove(ability);
        }

        private static bool Contains(IReadOnlyList<TraitInstance> abilities, TraitInstance ability)
        {
            foreach (var known in abilities)
                if (ReferenceEquals(known, ability))
                    return true;
            return false;
        }
    }
}
