using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Запись пешки в снимке боя: guid персонажа, сторона, номер в основном индексе, признак изгнания и состояние
    /// пешки. Участника и самой пешки здесь нет: участник при загрузке находится у адаптера по guid.
    /// </summary>
    /// <remarks>
    /// Формат сохранения: имя типа, пространство имён, сборка и имена свойств не переименовывать и не переносить.
    /// Загруженная запись не проверена — проверяет её загрузка боя.
    /// </remarks>
    [POCO]
    internal sealed class BattleSnapshotEntry
    {
        /// <summary>Пустая запись — для сериализатора</summary>
        public BattleSnapshotEntry()
        {
        }

        /// <summary>Запись снимка</summary>
        /// <param name="guid">Guid персонажа; у мобов пусто</param>
        /// <param name="side">Сторона: 0 — игрока, 1 — противника</param>
        /// <param name="number">Номер в основном индексе</param>
        /// <param name="isExiled">Пешка изгнана</param>
        /// <param name="pawnState">Состояние пешки</param>
        internal BattleSnapshotEntry(string guid, int side, int number, bool isExiled, PawnSaveData pawnState)
        {
            Guid = guid;
            Side = side;
            Number = number;
            IsExiled = isExiled;
            PawnState = pawnState;
        }

        /// <summary>Guid персонажа; у мобов пусто</summary>
        public string Guid { get; private set; }

        /// <summary>Сторона: 0 — игрока, 1 — противника</summary>
        public int Side { get; private set; }

        /// <summary>Номер в основном индексе</summary>
        public int Number { get; private set; }

        /// <summary>Пешка изгнана</summary>
        public bool IsExiled { get; private set; }

        /// <summary>Состояние пешки</summary>
        public PawnSaveData PawnState { get; private set; }
    }
}
