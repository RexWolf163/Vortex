#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Шесть характеристик персонажа для инспектора: ключ, путь роста в пресете и имя. По этому списку самопроверка
    /// обходит рост, а предпросмотр показывает значения.
    /// </summary>
    /// <remarks>
    /// Менять вместе с выбором роста по ключу в <see cref="Controllers.ExampleCharacterController"/>: пропущенная здесь
    /// характеристика молча останется без проверки и показа. Пути — имена полей состава.
    /// </remarks>
    internal static class CharacteristicRows
    {
        /// <summary>Характеристики в порядке полей пресета</summary>
        internal static IReadOnlyList<(string Key, string Field, string Title)> All { get; } = new[]
        {
            (ExampleParameterKeys.HpMax, "composition.health", "Здоровье"),
            (ExampleParameterKeys.ManaMax, "composition.mana", "Мана"),
            (ExampleParameterKeys.Attack, "composition.attack", "Атака"),
            (ExampleParameterKeys.Ability, "composition.abilityPower", "Сила способностей"),
            (ExampleParameterKeys.Luck, "composition.luck", "Удача"),
            (ExampleParameterKeys.Speed, "composition.speed", "Скорость")
        };
    }
}
#endif
