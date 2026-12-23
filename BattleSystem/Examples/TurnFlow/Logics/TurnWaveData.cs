using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;

namespace Vortex.BattleSystem.Examples.TurnFlow.Logics
{
    /// <summary>Данные волны нового отсчёта — расстановки или начала хода: формула темпа на момент постановки</summary>
    internal sealed class NewCountdownData
    {
        /// <summary>Данные с формулой</summary>
        /// <param name="formula">Формула отсчёта</param>
        internal NewCountdownData(CountdownFormula formula) => Formula = formula;

        /// <summary>Формула отсчёта</summary>
        internal CountdownFormula Formula { get; }
    }

    /// <summary>Данные волны сдвига времени: сколько вычесть из отсчёта каждой цели</summary>
    internal sealed class TimeAdvanceData
    {
        /// <summary>Данные со суммой</summary>
        /// <param name="amount">Сумма сдвига ×100, больше нуля</param>
        internal TimeAdvanceData(long amount) => Amount = amount;

        /// <summary>Сумма сдвига ×100</summary>
        internal long Amount { get; }
    }

    /// <summary>
    /// Данные волны конца хода без адресата: запись ходящей пешки, которую изгнали на её ходу. Цель такой волны —
    /// Наблюдатель; чей ход закончился, логики читают отсюда
    /// </summary>
    public sealed class ExiledTurnEndData
    {
        /// <summary>Данные с записью изгнанной</summary>
        /// <param name="mover">Запись ходящей пешки</param>
        internal ExiledTurnEndData(BattlePawnEntry mover) => Mover = mover;

        /// <summary>Запись ходящей пешки, изгнанной на своём ходу</summary>
        public BattlePawnEntry Mover { get; }
    }
}
