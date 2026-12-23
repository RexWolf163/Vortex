using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Пешки одного вида цели. Она же — содержимое метки <see cref="ExampleJournalTags.AbilityRandomTargets"/>: по
    /// записи на каждый случайный вид.
    /// </summary>
    public sealed class TargetGroup
    {
        /// <summary>Строка «вид → пешки»</summary>
        /// <param name="kind">Точный тип вида цели</param>
        /// <param name="pawns">Пешки по порядку; копируются. Пустой список — вид никого не нашёл</param>
        /// <exception cref="ArgumentNullException">Нет вида или списка</exception>
        /// <exception cref="ArgumentException">Тип — не конкретный вид цели; пустой элемент или повтор пешки</exception>
        internal TargetGroup(Type kind, IReadOnlyList<ExamplePawn> pawns)
        {
            if (kind == null)
                throw new ArgumentNullException(nameof(kind));
            if (!TargetKind.IsConcreteKind(kind))
                throw new ArgumentException($"Строка целей: {kind.Name} — не конкретный вид цели.", nameof(kind));
            Kind = kind;
            Pawns = PawnListCopy.Create(pawns, nameof(pawns));
        }

        /// <summary>Точный тип вида цели</summary>
        public Type Kind { get; }

        /// <summary>Пешки по порядку, без повторов; может быть пустым</summary>
        public IReadOnlyList<ExamplePawn> Pawns { get; }
    }
}
