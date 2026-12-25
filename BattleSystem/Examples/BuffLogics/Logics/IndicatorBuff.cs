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
    /// Показатель больше или меньше: пока бафф действует, меняет шанс крита, множитель крита, уклонение или получаемое
    /// лечение носителя на силу баффа.
    /// </summary>
    /// <remarks>
    /// Шансы и множитель крита меняются на процентные пункты, лечение — на процент. Имена полей заморожены: на них
    /// держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class IndicatorBuff : BuffModifierLogic
    {
        [SerializeField, Tooltip("Какой показатель носителя меняется.")]
        private BuffIndicator indicator;

        [SerializeField, Tooltip("Показатель становится больше или меньше.")]
        private BuffDirection direction;

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description =>
            $"{GetTitle()} {GetDirectionTitle(direction)} на силу баффа, " +
            $"{(ModifierType == ModifierType.Multiplicative ? "%" : "п. п.")}";

        /// <summary>Выбранный показатель</summary>
        public override BuffEffect Effect => indicator switch
        {
            BuffIndicator.CritChance => BuffEffect.CritChance,
            BuffIndicator.CritMultiplier => BuffEffect.CritMultiplier,
            BuffIndicator.Dodge => BuffEffect.Dodge,
            BuffIndicator.HealingReceived => BuffEffect.HealingReceived,
            _ => throw UnknownIndicator()
        };

        private protected override string ModifierKey => indicator switch
        {
            BuffIndicator.CritChance => ChanceModifierKeys.Crit,
            BuffIndicator.CritMultiplier => DamageModifierKeys.CritMultiplier,
            BuffIndicator.Dodge => ChanceModifierKeys.Dodge,
            BuffIndicator.HealingReceived => HealingModifierKeys.Received,
            _ => throw UnknownIndicator()
        };

        private protected override ModifierType ModifierType =>
            indicator == BuffIndicator.HealingReceived ? ModifierType.Multiplicative : ModifierType.Additive;

        private protected override long GetMagnitude(long strength) => ApplyDirection(strength, direction);

        private string GetTitle() => indicator switch
        {
            BuffIndicator.CritChance => "Шанс крита",
            BuffIndicator.CritMultiplier => "Множитель крита",
            BuffIndicator.Dodge => "Уклонение",
            BuffIndicator.HealingReceived => "Получаемое лечение",
            _ => throw UnknownIndicator()
        };

        private ArgumentOutOfRangeException UnknownIndicator() =>
            new(nameof(indicator), indicator, "Неизвестный показатель баффа.");
    }
}
