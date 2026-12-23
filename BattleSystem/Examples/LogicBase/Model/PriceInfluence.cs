using System;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.LogicBase.Model
{
    /// <summary>
    /// Влияние черты на цену способности: ресурс, проценты и единицы. Черта любой пешки пишет его в журнал кадра
    /// предрасчёта с меткой <see cref="ExampleJournalTags.AbilityPriceShift"/>.
    /// </summary>
    /// <remarks>
    /// Влияния одного ресурса складываются: сначала сумма процентов, потом сумма единиц. Влияние на ресурс, которого нет
    /// в цене способности, не действует. Приоритет реакции, которая пишет влияние, — строго выше 400: на 400 способность
    /// выносит ответ о цене, и более поздняя запись прерывает расчёт исключением.
    /// </remarks>
    public sealed class PriceInfluence
    {
        /// <summary>Влияние на цену; плюс — дороже, минус — дешевле</summary>
        /// <param name="resource">Ключ ресурса из цены способности</param>
        /// <param name="percent">Целые проценты: 20 = +20 %</param>
        /// <param name="units">Целые единицы ресурса, не ×100: 3 = +3 маны</param>
        /// <exception cref="ArgumentException">Ключ ресурса пуст</exception>
        public PriceInfluence(string resource, int percent, int units)
        {
            if (string.IsNullOrEmpty(resource))
                throw new ArgumentException("Влияние на цену: ключ ресурса пуст.", nameof(resource));

            Resource = resource;
            Percent = percent;
            Units = units;
        }

        /// <summary>Ключ ресурса из цены способности</summary>
        public string Resource { get; }

        /// <summary>Целые проценты: 20 = +20 %</summary>
        public int Percent { get; }

        /// <summary>Целые единицы ресурса, не ×100: 3 = +3 маны</summary>
        public int Units { get; }
    }
}
