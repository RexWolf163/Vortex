using System.Collections.Generic;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Лист пересчёта — модификаторы проходов одного пересчёта до сведения: поля пересчёта, по каждому — аддитивная
    /// сумма в шкале 10⁴ и множители в шкале 10⁶ в порядке сдачи, признак «лист открыт». Один на контекст расчёта,
    /// переиспользуется (пересчёт повторно не входит: в проходах вложенных вызовов нет). Только состояние: приём
    /// модификатора и итог поля — правила пересчёта. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Множители хранятся плоским списком с номером поля-владельца — без списка на поле и без выделений на пересчёт.
    /// </remarks>
    internal sealed class RecalcSheet
    {
        /// <summary>Лист открыт — идёт пересчёт</summary>
        internal bool IsOpen;

        /// <summary>Поля пересчёта в порядке сбора</summary>
        internal List<ParameterField> Fields { get; } = new();

        /// <summary>Аддитивная сумма поля в шкале 10⁴ — по номеру поля в <see cref="Fields"/></summary>
        internal List<long> Additive { get; } = new();

        /// <summary>Множители в шкале 10⁶ в порядке сдачи</summary>
        internal List<long> Multipliers { get; } = new();

        /// <summary>Номер поля-владельца множителя — по номеру в <see cref="Multipliers"/></summary>
        internal List<int> MultiplierOwners { get; } = new();
    }
}
