using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Проба выбора: что получится, если применить способность к этим целям. Проба на каждое сочетание целей, которые
    /// выбирает игрок; у способности без выбора — одна, с пустым списком целей.
    /// </summary>
    /// <remarks>
    /// Сначала смотреть <see cref="Answer"/>: черта вправе запретить или удорожить применение к отдельной цели, хотя
    /// общий ответ способности — «можно». При «нельзя» итоги, события и доли пусты.
    /// </remarks>
    public sealed class AbilityTrial
    {
        /// <summary>Проба; списки копируются</summary>
        /// <param name="answer">Ответ о доступности при этих целях</param>
        /// <param name="selectedTargets">Выбранные цели</param>
        /// <param name="pawns">Итоги пешек</param>
        /// <param name="events">События с шансом, уже сведённые</param>
        /// <param name="randomShares">Доли случайных видов цели</param>
        /// <exception cref="ArgumentNullException">Нет ответа или списка</exception>
        /// <exception cref="ArgumentException">Ответ «нельзя» с итогами, событиями или долями</exception>
        internal AbilityTrial(AvailabilityAnswer answer, IReadOnlyList<ExamplePawn> selectedTargets,
            IReadOnlyList<PawnOutcome> pawns, IReadOnlyList<ChanceEvent> events, IReadOnlyList<RandomShare> randomShares)
        {
            Answer = answer ?? throw new ArgumentNullException(nameof(answer));
            SelectedTargets = PawnListCopy.Create(selectedTargets, nameof(selectedTargets));
            Pawns = new ReadOnlyCollection<PawnOutcome>(new List<PawnOutcome>(pawns));
            Events = new ReadOnlyCollection<ChanceEvent>(new List<ChanceEvent>(events));
            RandomShares = new ReadOnlyCollection<RandomShare>(new List<RandomShare>(randomShares));
            if (!answer.IsAllowed && Pawns.Count + Events.Count + RandomShares.Count > 0)
                throw new ArgumentException("Проба с ответом «нельзя» не меняет пешек.", nameof(answer));
        }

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
