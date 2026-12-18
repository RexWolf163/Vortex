using System.Collections.Generic;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Отчёт одного действия: факты по порядку, метка действия владельца и признак «неполный» (расчёт прерван
    /// исключением). Чисел здесь нет — они в кадрах; фильтр вывода — у читателя. Не сохраняется.
    /// </summary>
    public sealed class CalculationReport
    {
        private bool _incomplete;

        /// <summary>
        /// Пустой отчёт действия
        /// </summary>
        /// <param name="actionTag">Метка действия владельца</param>
        internal CalculationReport(object actionTag) => ActionTag = actionTag;

        /// <summary>Метка действия владельца</summary>
        public object ActionTag { get; }

        /// <summary>Факты в порядке номеров</summary>
        internal List<Fact> Facts { get; } = new();

        /// <summary>Номер следующего факта — число записанных фактов (нумерация от 0, без отдельного счётчика)</summary>
        internal int NextNumber => Facts.Count;

        /// <summary>Число фактов</summary>
        public int Count => Facts.Count;

        /// <summary>Факт по порядковому номеру в отчёте</summary>
        /// <param name="index">Номер от 0</param>
        public Fact Get(int index) => Facts[index];

        /// <summary>Действие не завершено: расчёт прерван исключением</summary>
        public bool IsIncomplete => _incomplete;

        /// <summary>Пометить отчёт неполным</summary>
        internal void MarkIncomplete() => _incomplete = true;
    }
}
