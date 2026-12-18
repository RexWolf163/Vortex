using Vortex.BattleSystem.CoreV2.Logics;

namespace Vortex.BattleSystem.CoreV2.Abstractions
{
    /// <summary>
    /// Источник слотов для механизма капсулы (О4; отклонение О-86): логики слот-списка одного описания по позициям и
    /// состояние доступа логики к носителю на позицию. Позиции — порядок слотов пресета (И-Л3); у баффов слот «вне боя»
    /// — последняя позиция, <c>Logics.Count</c>.
    /// </summary>
    /// <typeparam name="TState">Состояние доступа логики к носителю</typeparam>
    /// <remarks>
    /// Реализация — <c>readonly struct</c> владельца слот-списка (правила баффов, способности), строится на один вызов
    /// капсулы и передаётся механизму по <c>in</c> как обобщённый параметр с ограничением <c>struct</c> — без упаковки и
    /// выделений. Не хранится. Правил выбора логик здесь нет — они в механизме капсулы.
    /// </remarks>
    public interface ISlotSource<TState>
    {
        /// <summary>Число слотов</summary>
        int Count { get; }

        /// <summary>
        /// Логика слота на позиции
        /// </summary>
        /// <param name="position">Позиция от 0 в порядке слотов</param>
        SlotLogic<TState> SlotAt(int position);

        /// <summary>
        /// Состояние доступа логики слота к носителю на время вызова
        /// </summary>
        /// <param name="position">Позиция от 0 в порядке слотов</param>
        TState StateFor(int position);
    }
}
