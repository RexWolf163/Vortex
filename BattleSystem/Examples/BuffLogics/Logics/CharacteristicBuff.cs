using System;
using UnityEngine;
using UnityEngine.Scripting;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Характеристика больше или меньше: пока бафф действует, меняет выбранную характеристику носителя на силу баффа, в
    /// единицах.
    /// </summary>
    /// <remarks>
    /// Логика только отдаёт поправку. Новое значение в параметр пешки записывает пересчёт характеристик — общая служба
    /// боя. Имена полей заморожены: на них держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class CharacteristicBuff : BuffModifierLogic
    {
        /// <summary>Характеристики с названиями: их же предлагает список поля <c>characteristicKey</c></summary>
        private static readonly (string Title, string Key)[] Characteristics =
        {
            ("Атака", ExampleParameterKeys.Attack),
            ("Сила способностей", ExampleParameterKeys.Ability),
            ("Удача", ExampleParameterKeys.Luck),
            ("Скорость", ExampleParameterKeys.Speed),
            ("Максимум здоровья", ExampleParameterKeys.HpMax),
            ("Максимум маны", ExampleParameterKeys.ManaMax)
        };

        [SerializeField, ValueDropdown("@CharacteristicOptions()"), Tooltip("Какая характеристика носителя меняется.")]
        private string characteristicKey = ExampleParameterKeys.Attack;

        [SerializeField, Tooltip("Характеристика становится больше или меньше.")]
        private BuffDirection direction;

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description =>
            $"Характеристика «{GetTitle()}» {GetDirectionTitle(direction)} на силу баффа, ед.";

        /// <summary>Характеристика — любая</summary>
        public override BuffEffect Effect => BuffEffect.Characteristic;

        private protected override string ModifierKey => characteristicKey;

        private protected override ModifierType ModifierType => ModifierType.Additive;

        private protected override long GetMagnitude(long strength) => ApplyDirection(strength, direction);

        private string GetTitle()
        {
            foreach (var option in Characteristics)
                if (option.Key == characteristicKey)
                    return option.Title;
            throw new ArgumentOutOfRangeException(nameof(characteristicKey), characteristicKey,
                "Неизвестная характеристика баффа.");
        }
    }
}
