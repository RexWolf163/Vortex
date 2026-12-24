using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Тип урона — ссылка по ключу на один тип из списка настроек «Математика боя». Пустой ключ — «Не определён».
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Поле способностей и баффов. Тип выбирают в инспекторе из списка; в коде создаётся только «Не определён»:
    /// ключ, вписанный мимо списка, обошёл бы настройки. Определённый тип код получает из списка —
    /// <see cref="Bus.CombatMathBus.GetDamageType"/>.</item>
    /// <item>Смысл «Не определён» задаёт логика, в которой стоит поле: у усиления и сопротивления это урон любого типа,
    /// у способности — её собственное правило, например тип базовой атаки. В расчёт урона передаётся только
    /// определённый тип.</item>
    /// <item>Объявлять поле с начальным значением <c>new()</c>: у объекта, созданного кодом, поле без него —
    /// <c>null</c>, а это не «Не определён».</item>
    /// <item>Ключ хранится в данных поля. Переименование типа в настройках требует перевыбора.</item>
    /// <item>Владелец поля обязан подключить самопроверку типа к своей (<c>SelfCheckNesting.AddNested</c>). Без этого
    /// потерянный ключ виден только в инспекторе, а в игре отказывают лишь расчёт урона и номер типа: усиление и
    /// сопротивление с таким типом молча не действуют.</item>
    /// </list>
    /// </remarks>
    [Serializable, InlineProperty]
    public sealed partial class DamageType : IEquatable<DamageType>
    {
        // Источники списка и ошибки — в редакторной части: в сборке игры их нет, поэтому имена заданы строкой
        [SerializeField, HideLabel, ValueDropdown("@KeyOptions()"),
         InfoBox("@LostKeyMessage()", InfoMessageType.Error, "@IsKeyLost()")]
        private string key = string.Empty;

        /// <summary>Тип выбран; <c>false</c> — «Не определён»</summary>
        public bool IsDefined => Key.Length > 0;

        /// <summary>Ключ типа из списка настроек; у «Не определён» — пустая строка</summary>
        internal string Key => key ?? string.Empty;

        /// <summary>Тип по ключу; ключ — только взятый из списка настроек</summary>
        /// <param name="listedKey">Ключ из списка</param>
        internal static DamageType FromListedKey(string listedKey) => new() { key = listedKey };

        /// <summary>Тот же тип урона: ключи совпадают порядково, с учётом регистра</summary>
        public bool Equals(DamageType other) =>
            other is not null && string.Equals(Key, other.Key, StringComparison.Ordinal);

        /// <inheritdoc/>
        public override bool Equals(object obj) => Equals(obj as DamageType);

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Key);

        /// <summary>Равенство по ключу; <c>null</c> равен только <c>null</c></summary>
        public static bool operator ==(DamageType left, DamageType right) =>
            left is null ? right is null : left.Equals(right);

        /// <summary>Неравенство по ключу</summary>
        public static bool operator !=(DamageType left, DamageType right) => !(left == right);
    }
}
