using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Посчитанное по одной способности до записи в предрасчёт: ответ, допустимые цели, числа запроса и пробы. Не
    /// меняется; негодное содержимое отклоняет конструктор — запись предрасчётов пешки уже не откажет на полпути.
    /// </summary>
    internal sealed class ForecastDraft
    {
        /// <summary>Черновик; списки копируются</summary>
        /// <param name="ability">Способность</param>
        /// <param name="answer">Ответ о доступности с ценой</param>
        /// <param name="selectableTargets">Кого может выбрать игрок, по видам цели</param>
        /// <param name="numbers">Числа запроса</param>
        /// <param name="trials">Пробы</param>
        /// <exception cref="ArgumentNullException">Нет способности, ответа, целей или списка</exception>
        /// <exception cref="ArgumentException">Пустая строка в списке; пробы при ответе «нельзя»</exception>
        internal ForecastDraft(TraitInstance ability, AvailabilityAnswer answer, TargetsByKind selectableTargets,
            IReadOnlyList<ImpactNumber> numbers, IReadOnlyList<AbilityTrial> trials)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Answer = answer ?? throw new ArgumentNullException(nameof(answer));
            SelectableTargets = selectableTargets ?? throw new ArgumentNullException(nameof(selectableTargets));
            Numbers = Copy(numbers, nameof(numbers));
            Trials = Copy(trials, nameof(trials));
            if (!answer.IsAllowed && Trials.Count > 0)
                throw new ArgumentException($"{ability}: пробы при ответе «нельзя».", nameof(trials));
        }

        /// <summary>Способность</summary>
        internal TraitInstance Ability { get; }

        /// <summary>Ответ о доступности с ценой</summary>
        internal AvailabilityAnswer Answer { get; }

        /// <summary>Кого может выбрать игрок, по видам цели</summary>
        internal TargetsByKind SelectableTargets { get; }

        /// <summary>Числа запроса</summary>
        internal IReadOnlyList<ImpactNumber> Numbers { get; }

        /// <summary>Пробы; пусто — ответ «нельзя» или пробы ещё не считались</summary>
        internal IReadOnlyList<AbilityTrial> Trials { get; }

        /// <summary>Тот же черновик с пробами</summary>
        /// <param name="trials">Пробы</param>
        internal ForecastDraft WithTrials(IReadOnlyList<AbilityTrial> trials) =>
            new(Ability, Answer, SelectableTargets, Numbers, trials);

        private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string name) where T : class
        {
            if (items == null)
                throw new ArgumentNullException(name);
            var copy = new List<T>(items.Count);
            foreach (var item in items)
                copy.Add(item ?? throw new ArgumentException($"Предрасчёт: пустая строка, {typeof(T).Name}.", name));
            return new ReadOnlyCollection<T>(copy);
        }
    }
}
