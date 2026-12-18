using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Неизменяемое множество видов обращения капсулы — на какие обращения отвечает логика. Хранится маской по номеру
    /// вида; <c>default</c> — пустое множество. Изменение — новой копией. Не сохраняется.
    /// </summary>
    public readonly struct CallKindSet : IEquatable<CallKindSet>
    {
        private readonly int _mask;

        private CallKindSet(int mask) => _mask = mask;

        /// <summary>Пустое множество</summary>
        public static readonly CallKindSet Empty = default;

        /// <summary>В множестве нет ни одного вида</summary>
        public bool IsEmpty => _mask == 0;

        /// <summary>Копия множества с добавленным видом</summary>
        public CallKindSet With(CallKind kind) => new(_mask | Bit(kind));

        /// <summary>Вид входит в множество</summary>
        public bool Contains(CallKind kind) => (_mask & Bit(kind)) != 0;

        /// <inheritdoc />
        public bool Equals(CallKindSet other) => _mask == other._mask;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is CallKindSet other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => _mask;

        /// <summary>Равенство по составу</summary>
        public static bool operator ==(CallKindSet left, CallKindSet right) => left.Equals(right);

        /// <summary>Неравенство по составу</summary>
        public static bool operator !=(CallKindSet left, CallKindSet right) => !left.Equals(right);

        private static int Bit(CallKind kind) => 1 << (int)kind;
    }
}
