using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.BuffLogics.Carriers;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Когда пересчитать характеристики: на входе в «бой» сверяет всех пешек и ставит пересчёт тем, у кого есть
    /// расхождения; во время боя ставит его по просьбе <see cref="CharacteristicRecalcReaction"/>. Считает и пишет
    /// <see cref="CharacteristicRecalcLogic"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>На входе ставить корень сразу нельзя: бой в этот момент рассылает смену этапа. Сверка идёт в следующем кадре,
    /// в фазе <c>PreUpdate</c> — раньше первого шага очереди ходов, который приходит в <c>Update</c>. Порядок держится на
    /// этих фазах.</item>
    /// <item>Поднят признак превью — сверка ждёт дальше, по кадру: при нём корень был бы пробным. Не поднимать его на
    /// входе в «бой», чтобы опустить в первом же кадре между <c>PreUpdate</c> и <c>Update</c>: очередь ходов сделает
    /// первый шаг раньше сверки, и первые отсчёты пойдут по прежней скорости.</item>
    /// <item>Действия, уже стоящие в очереди перед пересчётом, считаются по прежним характеристикам.</item>
    /// </list>
    /// </remarks>
    internal static class CharacteristicRecalcController
    {
        private static BuffLogicsCarrierProvider _provider;
        private static CancellationTokenSource _battleCts;

        /// <summary>Сброс на старте сессии: отмена сверки и ссылка на поставщика прошлой сессии</summary>
        internal static void ResetSession()
        {
            CancelBattle();
            _provider = null;
        }

        /// <summary>Поставщик носителя, от имени которого ставится пересчёт на входе в «бой»</summary>
        /// <param name="provider">Поставщик, зарегистрированный в бою</param>
        internal static void SetCarrierProvider(BuffLogicsCarrierProvider provider) => _provider = provider;

        /// <summary>Смена этапа боя: вход в «бой» — запланировать сверку, любой другой переход — отменить</summary>
        /// <param name="previous">Прежний этап</param>
        /// <param name="next">Новый этап</param>
        internal static void OnStateChanged(BattleState previous, BattleState next)
        {
            CancelBattle();
            if (next != BattleState.Battle)
                return;
            _battleCts = new CancellationTokenSource();
            RecalcOnEntry(_battleCts.Token).Forget();
        }

        /// <summary>Поставить пересчёт пешкам, кроме изгнанных; ставить некому — ничего</summary>
        /// <param name="executor">Носитель службы баффов этого боя</param>
        /// <param name="pawns">Пешки боя</param>
        /// <exception cref="InvalidOperationException">Носителя нет, или бой отклонил корень</exception>
        internal static void Place(ILogicCarrier executor, IReadOnlyList<BasePawn> pawns)
        {
            if (executor == null)
                throw new InvalidOperationException("Пересчёт характеристик: бой не взял носитель службы баффов.");
            var targets = new List<BasePawn>(pawns.Count);
            foreach (var pawn in pawns)
                if (!BattleBus.Data.Index.GetByPawn(pawn).IsExiled)
                    targets.Add(pawn);
            if (targets.Count == 0)
                return;
            if (BattleBus.PlaceObserverRoot(executor, ExampleCallKinds.CharacteristicRecalc, targets, null,
                    log => CheckResult(executor, log)) == null)
                throw new InvalidOperationException("Пересчёт характеристик: бой отклонил корень.");
        }

        private static async UniTaskVoid RecalcOnEntry(CancellationToken token)
        {
            do
            {
                if (await UniTask.NextFrame(PlayerLoopTiming.PreUpdate, token).SuppressCancellationThrow())
                    return;
            } while (ImpactWaveBus.IsPreview);

            try
            {
                var outdated = new List<BasePawn>();
                foreach (var entry in BattleBus.Data.Index.All)
                    if (!entry.IsExiled && CharacteristicRecalcLogic.IsOutdated(entry.Pawn))
                        outdated.Add(entry.Pawn);
                Place(_provider.Current, outdated);
            }
            catch (Exception exception)
            {
                Fault("сверка на входе в бой", exception);
            }
        }

        /// <summary>
        /// Конец пересчёта: оборванный пределом волны — «Отказ», иначе бой молча шёл бы дальше с непогашенными баффами
        /// погибших
        /// </summary>
        private static void CheckResult(ILogicCarrier executor, ImpactRootLog log)
        {
            if (ReferenceEquals(executor, _provider.Current) && BattleBus.Data.State == BattleState.Battle &&
                log.Status != RootStatus.Completed)
                Fault($"корень завершился со статусом {log.Status}", null);
        }

        /// <summary>«Отказ», пока бой в «бою»; иначе — ошибка в лог: исход не затирается</summary>
        private static void Fault(string where, Exception exception)
        {
            var text = $"Пересчёт характеристик: {where}";
            if (BattleBus.Data.State != BattleState.Battle || !BattleBus.Fault(text, exception))
                Log.Print(LogLevel.Error, $"{text} — {exception}", "BattleSystem.Examples.BuffLogics");
        }

        private static void CancelBattle()
        {
            _battleCts?.Cancel();
            _battleCts?.Dispose();
            _battleCts = null;
        }
    }
}
