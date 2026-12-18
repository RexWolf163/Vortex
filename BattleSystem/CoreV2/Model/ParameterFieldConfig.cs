using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Несохраняемая настройка поля параметра: ключ, вид и признак «целые единицы». Задаёт владелец модели при создании
    /// поля и повторно после загрузки. Равенство — по значению, ключ сравнивается порядково (Ordinal). <c>default</c> —
    /// «настройки нет». Не сохраняется.
    /// </summary>
    public readonly struct ParameterFieldConfig : IEquatable<ParameterFieldConfig>
    {
        /// <summary>
        /// Настройка поля
        /// </summary>
        /// <param name="key">Ключ поля — непустая строка</param>
        /// <param name="kind">Вид поля</param>
        /// <param name="wholeUnits">Значение поля округляется до целых единиц</param>
        /// <exception cref="ArgumentException">Пустой ключ</exception>
        public ParameterFieldConfig(string key, ParameterKind kind, bool wholeUnits)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Ключ поля параметра не задан.", nameof(key));
            Key = key;
            Kind = kind;
            WholeUnits = wholeUnits;
        }

        /// <summary>Ключ поля; у «настройки нет» — null</summary>
        public string Key { get; }

        /// <summary>Вид поля</summary>
        public ParameterKind Kind { get; }

        /// <summary>Значение поля округляется до целых единиц</summary>
        public bool WholeUnits { get; }

        /// <summary>Это «настройки нет»</summary>
        public bool IsNone => Key == null;

        /// <inheritdoc />
        public bool Equals(ParameterFieldConfig other) =>
            string.Equals(Key, other.Key, StringComparison.Ordinal) && Kind == other.Kind &&
            WholeUnits == other.WholeUnits;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is ParameterFieldConfig other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() =>
            HashCode.Combine(Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key), Kind, WholeUnits);

        /// <summary>Равенство настроек</summary>
        public static bool operator ==(ParameterFieldConfig left, ParameterFieldConfig right) => left.Equals(right);

        /// <summary>Неравенство настроек</summary>
        public static bool operator !=(ParameterFieldConfig left, ParameterFieldConfig right) => !left.Equals(right);
    }
}
