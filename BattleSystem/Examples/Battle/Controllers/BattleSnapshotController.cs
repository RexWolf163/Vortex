using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Pawn.Controllers;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Последний снимок боя — единственный писатель: собрать согласованный снимок по индексу и поставщику хода (без
    /// записи), принять снимок (собранный, загруженный, отложенный), отбросить. Что отдать сохранению, решает узел
    /// сохранения.
    /// </summary>
    /// <remarks>
    /// Сборка вызывает чужой код (пешки, поставщик хода), поэтому идёт до записи перехода: вызывающий после сборки
    /// перечитывает этап и только потом пишет.
    /// </remarks>
    internal static class BattleSnapshotController
    {
        /// <summary>
        /// Собрать снимок без записи: состояние каждой пешки по номерам, состояние хода от поставщика, зерно и журнал
        /// бросков, копии расширений боя. Отказ пешки или поставщика — null, ошибка в лог; поставщика нет — слот хода
        /// пуст. Собирается на простое ImpactWave
        /// </summary>
        /// <param name="state">Этап снимка: «бой» или «конец игры»</param>
        /// <param name="winner">Победитель снимка</param>
        /// <returns>Снимок; null — отказ, прежний снимок остаётся</returns>
        internal static BattleSnapshot Capture(BattleState state, int winner)
        {
            var all = BattleController.Data.Index.All;
            var entries = new BattleSnapshotEntry[all.Count];
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = all[i];
                var pawnState = entry.Pawn.TakeState();
                if (pawnState == null)
                {
                    BattleTools.Error($"Снимок боя не снят: пешка №{entry.Number} отказала; остаётся прежний.");
                    return null;
                }

                entries[i] = new BattleSnapshotEntry(entry.Guid, entry.Side, entry.Number, entry.IsExiled, pawnState);
            }

            string turnState = null;
            var provider = BattleSlotsController.Provider;
            if (provider != null)
            {
                turnState = provider.CaptureState();
                if (turnState == null)
                {
                    BattleTools.Error("Снимок боя не снят: поставщик состояния хода отказал; остаётся прежний.");
                    return null;
                }
            }

            var rolls = BattleController.Data.Rolls;
            return new BattleSnapshot(state, winner, entries, turnState, rolls.Seed.Value, rolls.Journal.GetList(),
                BattleExtensionController.CopyAll(BattleController.Data.Extensions));
        }

        /// <summary>
        /// Собрать снимок без записи, только если ImpactWave свободен и признак превью опущен; иначе снимка нет — его
        /// соберёт обработка простоя
        /// </summary>
        /// <param name="state">Этап снимка: «бой» или «конец игры»</param>
        /// <param name="winner">Победитель снимка</param>
        /// <returns>
        /// Снимок; null — ImpactWave занят, поднят признак превью или сборка отказала: прежний снимок остаётся
        /// </returns>
        internal static BattleSnapshot CaptureOnIdle(BattleState state, int winner) =>
            BattleIdleController.IsIdle ? Capture(state, winner) : null;

        /// <summary>Принять снимок — собранный, загруженный или отложенный из сохранения</summary>
        /// <param name="snapshot">Снимок</param>
        internal static void Accept(BattleSnapshot snapshot) => BattleController.Data.SetLastSnapshot(snapshot);

        /// <summary>Отбросить снимок</summary>
        internal static void Discard() => BattleController.Data.SetLastSnapshot(null);
    }
}
