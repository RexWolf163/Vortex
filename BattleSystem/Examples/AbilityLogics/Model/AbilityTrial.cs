using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Итог пробы: что получится, если применить способность к этим целям. Снят в конце пробы и живёт дольше признака
    /// превью: по таким итогам сравнивают варианты.
    /// </summary>
    /// <remarks>
    /// Сначала смотреть <see cref="Answer"/>: черта вправе запретить или удорожить применение к отдельной цели, хотя
    /// общий ответ способности — «можно». При «нельзя» итоги, события и доли пусты.
    /// </remarks>
    public sealed class AbilityTrial
    {
        /// <summary>Итог пробы; списки копируются</summary>
        /// <param name="ability">Способность</param>
        /// <param name="answer">Ответ о доступности при этих целях</param>
        /// <param name="selectedTargets">Выбранные цели</param>
        /// <param name="pawns">Итоги пешек</param>
        /// <param name="events">События с шансом, уже сведённые</param>
        /// <param name="randomShares">Доли случайных видов цели</param>
        /// <exception cref="ArgumentNullException">Нет способности, ответа или списка</exception>
        /// <exception cref="ArgumentException">Ответ «нельзя» с итогами, событиями или долями</exception>
        internal AbilityTrial(TraitInstance ability, AvailabilityAnswer answer,
            IReadOnlyList<ExamplePawn> selectedTargets, IReadOnlyList<PawnOutcome> pawns,
            IReadOnlyList<ChanceEvent> events, IReadOnlyList<RandomShare> randomShares)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Answer = answer ?? throw new ArgumentNullException(nameof(answer));
            SelectedTargets = PawnListCopy.Create(selectedTargets, nameof(selectedTargets));
            Pawns = new ReadOnlyCollection<PawnOutcome>(new List<PawnOutcome>(pawns));
            Events = new ReadOnlyCollection<ChanceEvent>(new List<ChanceEvent>(events));
            RandomShares = new ReadOnlyCollection<RandomShare>(new List<RandomShare>(randomShares));
            if (!answer.IsAllowed && Pawns.Count + Events.Count + RandomShares.Count > 0)
                throw new ArgumentException("Проба с ответом «нельзя» не меняет пешек.", nameof(answer));
        }

        /// <summary>Способность</summary>
        public TraitInstance Ability { get; }

        /// <summary>Можно ли применить к этим целям; причина отказа и цена — при этих же целях</summary>
        public AvailabilityAnswer Answer { get; }

        /// <summary>Выбранные цели — их же передают в запуск; пусто — способность цели не выбирает</summary>
        public IReadOnlyList<ExamplePawn> SelectedTargets { get; }

        /// <summary>
        /// Итоги пешек в порядке состава боя, только изменившиеся. События с шансом в них не входят, крит учтён только
        /// при шансе от 100 %
        /// </summary>
        public IReadOnlyList<PawnOutcome> Pawns { get; }

        /// <summary>
        /// События, которые случатся с шансом: по одному на цель, показатель и бафф, с наибольшим шансом за пробу.
        /// Уклонения и крита с шансом от 100 % здесь нет: их шанс — в числах предрасчёта
        /// </summary>
        public IReadOnlyList<ChanceEvent> Events { get; }

        /// <summary>
        /// Доли случайных видов цели: итоги посчитаны так, будто задеты все подходящие, а на деле — столько из стольких.
        /// Нет строки — задеты будут все
        /// </summary>
        public IReadOnlyList<RandomShare> RandomShares { get; }
    }
}
