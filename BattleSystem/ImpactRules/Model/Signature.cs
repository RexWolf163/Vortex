using System;
using System.Runtime.CompilerServices;
using Vortex.BattleSystem.ImpactRules.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Подпись срабатывания: носитель логик и вид обращения. Равенство — тот же носитель по ссылке и тот же вид
    /// (порядково). ImpactWave сравнивает подписи через <see cref="object.Equals(object, object)"/>, поэтому равенство
    /// переопределено. Не сохраняется.
    /// </summary>
    public readonly struct Signature : IEquatable<Signature>
    {
        /// <summary>Подпись</summary>
        /// <param name="carrier">Носитель логик</param>
        /// <param name="callKind">Вид обращения</param>
        /// <exception cref="ArgumentNullException">Нет носителя</exception>
        /// <exception cref="ArgumentException">Пустой вид</exception>
        public Signature(ILogicCarrier carrier, string callKind)
        {
            if (string.IsNullOrEmpty(callKind))
                throw new ArgumentException("Вид обращения подписи не задан.", nameof(callKind));
            Carrier = carrier ?? throw new ArgumentNullException(nameof(carrier));
            CallKind = callKind;
        }

        /// <summary>Носитель логик</summary>
        public ILogicCarrier Carrier { get; }

        /// <summary>Вид обращения</summary>
        public string CallKind { get; }

        /// <inheritdoc />
        public bool Equals(Signature other) =>
            ReferenceEquals(Carrier, other.Carrier) && string.Equals(CallKind, other.CallKind, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is Signature other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() =>
            HashCode.Combine(Carrier == null ? 0 : RuntimeHelpers.GetHashCode(Carrier),
                CallKind == null ? 0 : StringComparer.Ordinal.GetHashCode(CallKind));

        /// <summary>Равенство подписей</summary>
        public static bool operator ==(Signature left, Signature right) => left.Equals(right);

        /// <summary>Неравенство подписей</summary>
        public static bool operator !=(Signature left, Signature right) => !left.Equals(right);

        /// <inheritdoc />
        public override string ToString() => $"{Carrier}:{CallKind}";
    }
}
