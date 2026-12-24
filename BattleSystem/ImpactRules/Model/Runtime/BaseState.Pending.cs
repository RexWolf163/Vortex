using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;

namespace Vortex.BattleSystem.ImpactRules.Model.Runtime
{
    /// <summary>
    /// Пешки, чей список полей для ImpactWave изменён изнутри кадра и ещё не опубликован: в пределах кадра списки
    /// участника неизменны, публикация — в делегате текущего корня. Писатель множества — контроллер отложенной
    /// публикации. Признак сбора данных носителя — областью <see cref="EnterCollecting"/>. Сбрасывается на старте сессии;
    /// множество — ещё и при снятии сбоя ImpactWave (контроллер отложенной публикации).
    /// </summary>
    internal static partial class BaseState
    {
        /// <summary>Пешки с неопубликованными полями (по ссылке)</summary>
        internal static HashSet<BasePawn> PendingFieldPawns { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        /// Пешки, чей набор носителей изменился, а подписчики ещё не знают (по ссылке). Писатель — контроллер оповещения о
        /// носителях
        /// </summary>
        internal static HashSet<BasePawn> CarrierChangedPawns { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        /// Пешки, чьи реактивные значения параметров показывают итог превью (по ссылке), — до опускания признака. Писатель —
        /// контроллер публикации значений
        /// </summary>
        internal static HashSet<BasePawn> PreviewValuePawns { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>Идёт вызов носителя, отдающего данные (модификаторы, реакции): команды набора из него отклоняются</summary>
        internal static bool Collecting { get; private set; }

        /// <summary>
        /// Отметить вызов носителя, отдающего данные; выход из области возвращает прежнее значение — вложенный сбор не
        /// снимает отметку внешнего
        /// </summary>
        internal static CollectingScope EnterCollecting()
        {
            var previous = Collecting;
            Collecting = true;
            return new CollectingScope(previous);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPendingOnSessionStart()
        {
            PendingFieldPawns.Clear();
            CarrierChangedPawns.Clear();
            PreviewValuePawns.Clear();
            Collecting = false;
        }

        /// <summary>Область сбора: при выходе возвращает прежнее значение признака</summary>
        internal readonly struct CollectingScope : IDisposable
        {
            private readonly bool _previous;

            internal CollectingScope(bool previous) => _previous = previous;

            public void Dispose() => Collecting = _previous;
        }
    }
}
