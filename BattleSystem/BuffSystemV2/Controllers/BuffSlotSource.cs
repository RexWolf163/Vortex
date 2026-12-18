using System;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Logics;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Источник слотов описания баффа для механизма капсулы на один вызов (О4; отклонения О-86, О-98 Д8-3): основной
    /// список логик по позициям, слот «вне боя» — последней позицией (<c>Logics.Count</c>), состояние доступа логики к
    /// экземпляру. Адаптер вызова, не модель данных: правил и хранения здесь нет, состояние доступа выдаёт контроллер
    /// экземпляра. Строится на вызов телом капсулы описания, передаётся по <c>in</c>, без выделений. Не сохраняется.
    /// </summary>
    internal readonly struct BuffSlotSource : ISlotSource<BuffLogicState>
    {
        private readonly BuffDefinition _definition;
        private readonly BuffInstance _instance;

        /// <summary>
        /// Источник слотов
        /// </summary>
        /// <param name="definition">Построенное описание баффа</param>
        /// <param name="instance">Экземпляр для состояния доступа; null — только для сверки типов входа (до поиска или
        /// создания экземпляра)</param>
        internal BuffSlotSource(BuffDefinition definition, BuffInstance instance)
        {
            _definition = definition;
            _instance = instance;
        }

        /// <summary>Число слотов: основной список и слот «вне боя», если задан</summary>
        public int Count => _definition.Logics.Count + (_definition.OutOfBattle == null ? 0 : 1);

        /// <summary>
        /// Логика слота на позиции: основной список, затем слот «вне боя»
        /// </summary>
        /// <param name="position">Позиция от 0</param>
        /// <exception cref="ArgumentOutOfRangeException">Позиция вне слотов</exception>
        public SlotLogic<BuffLogicState> SlotAt(int position)
        {
            var logics = _definition.Logics;
            if (position >= 0 && position < logics.Count)
                return logics[position];
            if (position == logics.Count && _definition.OutOfBattle != null)
                return _definition.OutOfBattle;
            throw new ArgumentOutOfRangeException(nameof(position), position, "Позиция вне слотов описания баффа.");
        }

        /// <summary>
        /// Состояние доступа логики слота к экземпляру на время вызова
        /// </summary>
        /// <param name="position">Позиция от 0</param>
        /// <exception cref="InvalidOperationException">Экземпляра нет (источник для сверки типов входа) или он не
        /// связан</exception>
        /// <exception cref="ArgumentOutOfRangeException">Позиция вне построенных карт</exception>
        public BuffLogicState StateFor(int position)
        {
            if (_instance == null)
                throw new InvalidOperationException(
                    "Источник слотов без экземпляра: состояние доступа логики недоступно (только сверка типов входа).");
            return _instance.StateFor(position);
        }
    }
}
