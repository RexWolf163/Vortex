using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Исход боя: заявка исхода по операции (одна — победитель выставляется один раз) и правила «сторона пала»: на
    /// простое — нет живых неизгнанных пешек, на старте из данных — сторона пуста; пали обе — победитель сторона 1
    /// (поражение стороны 0). Переход в «конец игры» выполняет машина состояний.
    /// </summary>
    internal static class BattleOutcomeController
    {
        /// <summary>Есть заявка исхода</summary>
        internal static bool HasPending => BattleController.Data.PendingWinner != BattleData.NoWinner;

        /// <summary>Заявка исхода</summary>
        /// <param name="winnerSide">Номер стороны-победителя: 0 или 1</param>
        /// <returns>Принята; нет — сторона вне 0 и 1 или заявка уже есть (ошибка в лог)</returns>
        internal static bool Request(int winnerSide)
        {
            if (winnerSide != 0 && winnerSide != 1)
                return Refuse($"сторона-победитель {winnerSide} — не 0 и не 1");
            if (HasPending)
                return Refuse($"заявка исхода уже есть — победитель {BattleController.Data.PendingWinner}");

            BattleController.Data.SetPendingWinner(winnerSide);
            return true;
        }

        /// <summary>Победитель по заявке исхода</summary>
        /// <returns>Номер стороны; <see cref="BattleData.NoWinner"/> — заявки нет</returns>
        internal static int PendingWinner() => BattleController.Data.PendingWinner;

        /// <summary>Исход на простое: пала ли сторона — у неё нет живых неизгнанных пешек</summary>
        /// <returns>Номер стороны-победителя; <see cref="BattleData.NoWinner"/> — обе стороны стоят</returns>
        internal static int CheckFallen()
        {
            var index = BattleController.Data.Index;
            return Decide(!HasStanding(index.GetSide(0)), !HasStanding(index.GetSide(1)));
        }

        /// <summary>Исход старта из данных: сторона пуста</summary>
        /// <returns>Номер стороны-победителя; <see cref="BattleData.NoWinner"/> — обе стороны есть</returns>
        internal static int CheckEmpty()
        {
            var index = BattleController.Data.Index;
            return Decide(index.GetSide(0).Count == 0, index.GetSide(1).Count == 0);
        }

        private static int Decide(bool sideZeroFallen, bool sideOneFallen)
        {
            if (sideZeroFallen)
                return 1;
            return sideOneFallen ? 0 : BattleData.NoWinner;
        }

        private static bool HasStanding(IReadOnlyList<BattlePawnEntry> side)
        {
            for (var i = 0; i < side.Count; i++)
                if (!side[i].IsExiled && !side[i].Pawn.IsDead())
                    return true;
            return false;
        }

        private static bool Refuse(string problem)
        {
            BattleTools.Error($"Завершение боя исходом отклонено: {problem}.");
            return false;
        }
    }
}
