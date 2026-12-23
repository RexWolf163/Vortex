using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Ответ о доступности способности: «можно» или «нельзя» с причиной и итог цены по ресурсам. Содержимое меток
    /// <see cref="ExampleJournalTags.AbilityAllowed"/> и <see cref="ExampleJournalTags.AbilityRefused"/>.
    /// </summary>
    public sealed class AvailabilityAnswer
    {
        private AvailabilityAnswer(string reasonKey, IReadOnlyList<PriceLine> lines)
        {
            if (lines == null)
                throw new ArgumentNullException(nameof(lines));
            var copy = new List<PriceLine>(lines.Count);
            foreach (var line in lines)
            {
                if (line == null)
                    throw new ArgumentException("Ответ о доступности: пустая строка цены.", nameof(lines));
                if (reasonKey == null && !line.IsEnough)
                    throw new ArgumentException($"Ответ «можно»: ресурса «{line.Resource}» не хватает.", nameof(lines));
                copy.Add(line);
            }

            ReasonKey = reasonKey;
            Lines = new ReadOnlyCollection<PriceLine>(copy);
        }

        /// <summary>Ответ «можно»</summary>
        /// <param name="lines">Строки цены; копируются. Способность без цены — пустой список</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Пустая строка или ресурса не хватает</exception>
        internal static AvailabilityAnswer Allowed(IReadOnlyList<PriceLine> lines) => new(null, lines);

        /// <summary>Ответ «нельзя»</summary>
        /// <param name="reasonKey">Ключ причины: <see cref="AbilityRefusalReasons"/> или ключ черты-запрета</param>
        /// <param name="lines">Строки цены; копируются. Отказ до расчёта цены — пустой список</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Ключ причины или строка цены пусты</exception>
        internal static AvailabilityAnswer Refused(string reasonKey, IReadOnlyList<PriceLine> lines) =>
            string.IsNullOrEmpty(reasonKey)
                ? throw new ArgumentException("Ответ «нельзя» без причины.", nameof(reasonKey))
                : new AvailabilityAnswer(reasonKey, lines);

        /// <summary>«Можно»; иначе «нельзя»</summary>
        public bool IsAllowed => ReasonKey == null;

        /// <summary>Ключ причины отказа; у ответа «можно» — null</summary>
        public string ReasonKey { get; }

        /// <summary>Итог цены по ресурсам; может быть пустым</summary>
        public IReadOnlyList<PriceLine> Lines { get; }
    }
}
