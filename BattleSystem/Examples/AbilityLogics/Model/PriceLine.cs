using System;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Итог цены по одному ресурсу: сколько спишется и хватает ли</summary>
    public sealed class PriceLine
    {
        /// <summary>Строка цены</summary>
        /// <param name="resource">Ключ ресурса</param>
        /// <param name="total">Итог с влияниями черт, целые единицы, не ×100</param>
        /// <param name="isEnough">Ресурса хватает</param>
        /// <exception cref="ArgumentException">Ключ ресурса пуст</exception>
        /// <exception cref="ArgumentOutOfRangeException">Итог меньше 0</exception>
        internal PriceLine(string resource, long total, bool isEnough)
        {
            if (string.IsNullOrEmpty(resource))
                throw new ArgumentException("Строка цены: ключ ресурса пуст.", nameof(resource));
            if (total < 0)
                throw new ArgumentOutOfRangeException(nameof(total), total, $"Строка цены «{resource}»: итог меньше 0.");
            Resource = resource;
            Total = total;
            IsEnough = isEnough;
        }

        /// <summary>Ключ ресурса</summary>
        public string Resource { get; }

        /// <summary>Итог с влияниями черт, целые единицы, не ×100</summary>
        public long Total { get; }

        /// <summary>Ресурса хватает</summary>
        public bool IsEnough { get; }
    }
}
