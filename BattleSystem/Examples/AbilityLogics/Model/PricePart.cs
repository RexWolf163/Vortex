using System;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Часть цены способности до влияний черт: ресурс, сумма и сколько доступно к трате. Содержимое метки
    /// <see cref="ExampleJournalTags.AbilityPrice"/>.
    /// </summary>
    public sealed class PricePart
    {
        /// <summary>Часть цены</summary>
        /// <param name="resource">Ключ ресурса</param>
        /// <param name="sum">Сумма, целые единицы, не ×100</param>
        /// <param name="available">Доступно к трате, целые единицы, не ×100</param>
        /// <exception cref="ArgumentException">Ключ ресурса пуст</exception>
        /// <exception cref="ArgumentOutOfRangeException">Сумма или доступное меньше 0</exception>
        internal PricePart(string resource, long sum, long available)
        {
            if (string.IsNullOrEmpty(resource))
                throw new ArgumentException("Часть цены: ключ ресурса пуст.", nameof(resource));
            if (sum < 0)
                throw new ArgumentOutOfRangeException(nameof(sum), sum, $"Часть цены «{resource}»: сумма меньше 0.");
            if (available < 0)
                throw new ArgumentOutOfRangeException(nameof(available), available,
                    $"Часть цены «{resource}»: доступное меньше 0.");
            Resource = resource;
            Sum = sum;
            Available = available;
        }

        /// <summary>Ключ ресурса</summary>
        public string Resource { get; }

        /// <summary>Сумма до влияний, целые единицы, не ×100</summary>
        public long Sum { get; }

        /// <summary>Доступно к трате, целые единицы, не ×100</summary>
        public long Available { get; }
    }
}
