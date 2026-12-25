using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Посчитанное по одной способности до записи в предрасчёт: ответ, допустимые цели и числа запроса. Не меняется;
    /// негодное содержимое отклоняет конструктор — запись предрасчётов пешки уже не откажет на полпути.
    /// </summary>
    internal sealed class ForecastDraft
    {
        /// <summary>Черновик; списки копируются</summary>
        /// <param name="ability">Способность</param>
        /// <param name="answer">Ответ о доступности с ценой</param>
        /// <param name="selectableTargets">Кого может выбрать игрок, по выбору на сторону</param>
        /// <param name="numbers">Числа запроса</param>
        /// <exception cref="ArgumentNullException">Нет способности, ответа, целей или списка</exception>
        /// <exception cref="ArgumentException">Пустая строка в списке</exception>
        internal ForecastDraft(TraitInstance ability, AvailabilityAnswer answer,
            IReadOnlyList<TargetSelection> selectableTargets, IReadOnlyList<ImpactNumber> numbers)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Answer = answer ?? throw new ArgumentNullException(nameof(answer));
            if (selectableTargets == null)
                throw new ArgumentNullException(nameof(selectableTargets));
            SelectableTargets = new ReadOnlyCollection<TargetSelection>(new List<TargetSelection>(selectableTargets));
            if (numbers == null)
                throw new ArgumentNullException(nameof(numbers));
            var copy = new List<ImpactNumber>(numbers.Count);
            foreach (var number in numbers)
                copy.Add(number ?? throw new ArgumentException("Предрасчёт: пустая строка чисел.", nameof(numbers)));
            Numbers = new ReadOnlyCollection<ImpactNumber>(copy);
        }

        /// <summary>Способность</summary>
        internal TraitInstance Ability { get; }

        /// <summary>Ответ о доступности с ценой</summary>
        internal AvailabilityAnswer Answer { get; }

        /// <summary>Кого может выбрать игрок, по выбору на сторону</summary>
        internal IReadOnlyList<TargetSelection> SelectableTargets { get; }

        /// <summary>Числа запроса</summary>
        internal IReadOnlyList<ImpactNumber> Numbers { get; }
    }
}
