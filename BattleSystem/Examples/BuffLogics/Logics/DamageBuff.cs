using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Урон больше или меньше: пока бафф действует, меняет наносимый или получаемый носителем урон на процент, равный
    /// силе баффа.
    /// </summary>
    /// <remarks>
    /// Получаемый урон меняется через сопротивление: «больше» — это отрицательное сопротивление. Тип урона «Не
    /// определён» — урон любого типа. Имена полей заморожены: на них держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class DamageBuff : BuffModifierLogic
    {
        [SerializeField, Tooltip("Какой урон меняется: который носитель наносит или который получает.")]
        private BuffDamageSide side;

        [SerializeField, Tooltip("Тип урона из настроек «Математика боя»; «Не определён» — любой.")]
        private DamageType damageType = new();

        [SerializeField, Tooltip("Урон становится больше или меньше.")]
        private BuffDirection direction;

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description =>
            $"{GetSideTitle()} урон {(damageType.IsDefined ? "выбранного типа" : "любого типа")} " +
            $"{GetDirectionTitle(direction)} на силу баффа, %.";

        /// <summary>Наносимый или получаемый урон; тип урона не различается</summary>
        public override BuffEffect Effect => side switch
        {
            BuffDamageSide.Dealt => BuffEffect.DamageDealt,
            BuffDamageSide.Received => BuffEffect.DamageReceived,
            _ => throw UnknownSide()
        };

        private protected override string ModifierKey => side switch
        {
            BuffDamageSide.Dealt => DamageModifierKeys.Boost(damageType),
            BuffDamageSide.Received => DamageModifierKeys.Resist(damageType),
            _ => throw UnknownSide()
        };

        private protected override ModifierType ModifierType => ModifierType.Multiplicative;

        private protected override long GetMagnitude(long strength)
        {
            var change = ApplyDirection(strength, direction);
            return side == BuffDamageSide.Received ? -change : change;
        }

        private string GetSideTitle() => side switch
        {
            BuffDamageSide.Dealt => "Наносимый",
            BuffDamageSide.Received => "Получаемый",
            _ => throw UnknownSide()
        };

        private ArgumentOutOfRangeException UnknownSide() =>
            new(nameof(side), side, "Неизвестная сторона урона баффа.");
    }
}
