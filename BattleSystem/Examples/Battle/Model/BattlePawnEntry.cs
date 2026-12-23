using System;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Запись пешки в составе боя: пешка, номер в основном индексе, сторона, guid персонажа, участник и признак
    /// изгнания. Всё, кроме признака изгнания, неизменно. Пишет только контроллер боя; проверок стороны и номера здесь
    /// нет — номера подряд задаёт писатель индекса.
    /// </summary>
    public sealed class BattlePawnEntry
    {
        /// <summary>Запись пешки</summary>
        /// <param name="pawn">Пешка; null — исключение</param>
        /// <param name="number">Номер в основном индексе</param>
        /// <param name="side">Сторона: 0 — игрока, 1 — противника</param>
        /// <param name="guid">Guid персонажа; у мобов пусто</param>
        /// <param name="participant">Участник; null у мобов и у участника, не найденного при загрузке</param>
        /// <exception cref="ArgumentNullException">Пешка не задана</exception>
        internal BattlePawnEntry(ExamplePawn pawn, int number, int side, string guid, IBattleParticipant participant)
        {
            Pawn = pawn ?? throw new ArgumentNullException(nameof(pawn));
            Number = number;
            Side = side;
            Guid = guid;
            Participant = participant;
        }

        /// <summary>Пешка</summary>
        public ExamplePawn Pawn { get; }

        /// <summary>Номер в основном индексе: подряд с 0, сторона 0 первой</summary>
        public int Number { get; }

        /// <summary>Сторона: 0 — игрока, 1 — противника</summary>
        public int Side { get; }

        /// <summary>Guid персонажа; у мобов пусто</summary>
        public string Guid { get; }

        /// <summary>
        /// Участник — для переноса результата; закрыт от внешних читателей: приём переноса вызывает только процесс
        /// переноса. Null — переноса этой пешке нет
        /// </summary>
        internal IBattleParticipant Participant { get; }

        /// <summary>
        /// Пешка изгнана: вне «загрузки» не обрабатывается расчётом (в «загрузке» проходит подготовку, как остальные),
        /// остаётся в модели до конца боя, в исходе — павшая. Меняется один раз, с false на true, — изгнанием; при
        /// загрузке из сохранения запись создаётся с сохранённым признаком
        /// </summary>
        public bool IsExiled { get; internal set; }
    }
}
