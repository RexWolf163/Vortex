using System;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Два числа роста одной характеристики персонажа: K и бонус за уровень. Значение характеристики по ним даёт
    /// формула роста — она и решает, что эти числа значат.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Какая это характеристика, рост не знает: это известно тому, кто его хранит.</item>
    /// <item>Границы (K и бонус не меньше 0, у здоровья K не меньше 1) проверяет самопроверка пресета, не сам
    /// рост.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    internal sealed class CharacterGrowth
    {
        [SerializeField, Tooltip("K — основа характеристики в целых единицах, не ×100.")]
        private int k;

        [SerializeField, Tooltip("Бонус за уровень; может быть дробным.")]
        private float levelBonus;

        /// <summary>K — основа характеристики в целых единицах, не ×100</summary>
        internal int K => k;

        /// <summary>Бонус за уровень; может быть дробным</summary>
        internal float LevelBonus => levelBonus;
    }
}
