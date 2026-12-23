using System;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Запись основы «цель недоступна» — законный исход, при котором капсула пешки выходит без эффекта: цель, причина,
    /// исполнитель (нет при причине «не указан»; при «источник недоступен» — может не быть) и вид обращения.
    /// </summary>
    public readonly struct TargetUnavailableFact
    {
        /// <summary>Запись</summary>
        /// <param name="target">Цель</param>
        /// <param name="reason">Причина; не <see cref="UnavailableReason.None"/></param>
        /// <param name="executor">Исполнитель или null</param>
        /// <param name="callKind">Вид обращения</param>
        /// <exception cref="ArgumentNullException">Нет цели</exception>
        /// <exception cref="ArgumentException">Причина не заполнена</exception>
        public TargetUnavailableFact(BasePawn target, UnavailableReason reason, ILogicCarrier executor, string callKind)
        {
            if (reason == UnavailableReason.None)
                throw new ArgumentException("Причина записи «цель недоступна» не заполнена.", nameof(reason));
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Reason = reason;
            Executor = executor;
            CallKind = callKind;
        }

        /// <summary>Цель</summary>
        public BasePawn Target { get; }

        /// <summary>Причина</summary>
        public UnavailableReason Reason { get; }

        /// <summary>Исполнитель; null при причине «не указан», может быть null при «источник недоступен»</summary>
        public ILogicCarrier Executor { get; }

        /// <summary>Вид обращения</summary>
        public string CallKind { get; }

        /// <inheritdoc />
        public override string ToString() => $"Цель недоступна: {Target}, {Reason}, {Executor}, {CallKind}";
    }
}
