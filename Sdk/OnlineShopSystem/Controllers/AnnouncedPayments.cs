using System.Collections.Generic;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Набор платежей, о котором уже объявлено: по нему видно, изменились ли платежи с прошлого объявления.
    /// </summary>
    internal sealed class AnnouncedPayments
    {
        /// <summary>Guid товара → id платежей; товаров без платежей здесь нет</summary>
        private Dictionary<string, string[]> _known = new();

        /// <summary>Сравнить платежи с прежним набором и запомнить их</summary>
        /// <param name="payments">Guid товара → id платежей; не меняется и не хранится</param>
        /// <returns><c>true</c> — набор изменился, о нём пора объявить</returns>
        internal bool Update(Dictionary<string, List<string>> payments)
        {
            if (IsKnown(payments))
                return false;

            _known = Copy(payments);
            return true;
        }

        private static Dictionary<string, string[]> Copy(Dictionary<string, List<string>> payments)
        {
            var copy = new Dictionary<string, string[]>();
            foreach (var pair in payments)
                if (pair.Value.Count > 0)
                    copy.Add(pair.Key, pair.Value.ToArray());
            return copy;
        }

        // Пустой список после отзыва — то же, что отсутствие товара
        private bool IsKnown(Dictionary<string, List<string>> payments)
        {
            var count = 0;
            foreach (var pair in payments)
            {
                if (pair.Value.Count == 0)
                    continue;

                count++;
                if (!_known.TryGetValue(pair.Key, out var known) || known.Length != pair.Value.Count)
                    return false;

                for (var i = 0; i < known.Length; i++)
                    if (known[i] != pair.Value[i])
                        return false;
            }

            return count == _known.Count;
        }
    }
}
