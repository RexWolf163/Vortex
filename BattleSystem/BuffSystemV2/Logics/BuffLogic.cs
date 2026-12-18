using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Logics;

namespace Vortex.BattleSystem.BuffSystemV2.Logics
{
    /// <summary>
    /// Шаг поведения баффа: логика слота с доступом к своему экземпляру и объявлениями своих и читаемых чужих ключей
    /// метаданных (отклонение О-17). Номеров ключей в метаданных экземпляра здесь нет — их ставит связывание в карты
    /// состояния. Требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </summary>
    [Serializable]
    public abstract class BuffLogic : SlotLogic<BuffLogicState>
    {
        /// <summary>Конструктор наследника</summary>
        protected BuffLogic()
        {
        }

        /// <summary>
        /// Свои ключи метаданных: имя — константа класса и суффикс из параметров слота; локальный номер — позиция в
        /// списке. Читают построение описания и самопроверка.
        /// </summary>
        public abstract IReadOnlyList<string> OwnKeys { get; }

        /// <summary>
        /// Читаемые чужие ключи метаданных (кросс-поведение связанных логик): имя — константа класса соседа и суффикс
        /// из параметров слота; локальный номер — позиция в списке. Читают построение описания и самопроверка.
        /// </summary>
        public abstract IReadOnlyList<string> ForeignKeys { get; }
    }
}
