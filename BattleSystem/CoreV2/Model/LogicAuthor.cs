using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Идентичность слота логики в расчёте: идентификатор носителя логики (экземпляра баффа или способности) и
    /// стабильный идентификатор слота пресета. Им подписываются вклады и коррекции, по нему строится цепочка источников
    /// и указывается автор факта. Сравнение — порядковое (Ordinal). <c>default</c> — «без автора» (вклад владельца
    /// расчёта). Не сохраняется.
    /// </summary>
    public readonly struct LogicAuthor : IEquatable<LogicAuthor>
    {
        /// <summary>
        /// Автор с непустыми идентификаторами
        /// </summary>
        /// <param name="carrierId">Идентификатор носителя логики — экземпляра баффа или способности</param>
        /// <param name="slotId">Стабильный идентификатор слота пресета</param>
        /// <exception cref="ArgumentException">Пустой идентификатор</exception>
        public LogicAuthor(string carrierId, string slotId)
        {
            if (string.IsNullOrEmpty(carrierId))
                throw new ArgumentException("Идентификатор носителя логики не задан.", nameof(carrierId));
            if (string.IsNullOrEmpty(slotId))
                throw new ArgumentException("Идентификатор слота не задан.", nameof(slotId));
            CarrierId = carrierId;
            SlotId = slotId;
        }

        /// <summary>«Без автора»</summary>
        public static readonly LogicAuthor None = default;

        /// <summary>Идентификатор носителя логики; у «без автора» — null</summary>
        public string CarrierId { get; }

        /// <summary>Стабильный идентификатор слота; у «без автора» — null</summary>
        public string SlotId { get; }

        /// <summary>Это «без автора»</summary>
        public bool IsNone => CarrierId == null;

        /// <inheritdoc />
        public bool Equals(LogicAuthor other) =>
            string.Equals(CarrierId, other.CarrierId, StringComparison.Ordinal) &&
            string.Equals(SlotId, other.SlotId, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is LogicAuthor other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(
            CarrierId == null ? 0 : StringComparer.Ordinal.GetHashCode(CarrierId),
            SlotId == null ? 0 : StringComparer.Ordinal.GetHashCode(SlotId));

        /// <summary>Равенство идентичностей</summary>
        public static bool operator ==(LogicAuthor left, LogicAuthor right) => left.Equals(right);

        /// <summary>Неравенство идентичностей</summary>
        public static bool operator !=(LogicAuthor left, LogicAuthor right) => !left.Equals(right);

        /// <inheritdoc />
        public override string ToString() => IsNone ? "<без автора>" : $"{CarrierId}/{SlotId}";
    }
}
