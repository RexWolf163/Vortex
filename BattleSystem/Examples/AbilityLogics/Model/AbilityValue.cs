using System;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Число способности для показа: какая логика его назвала и сколько. У логики одно число, поэтому что оно значит,
    /// говорит она сама. Чем его рисовать, решает интерфейс.
    /// </summary>
    public readonly struct AbilityValue
    {
        /// <summary>Число способности</summary>
        /// <param name="logic">Тип логики, которая его назвала</param>
        /// <param name="number">Число ×100</param>
        /// <param name="effect">Эффект баффа; число не от баффа — <see cref="BuffEffect.None"/></param>
        /// <exception cref="ArgumentNullException">Нет типа логики</exception>
        public AbilityValue(Type logic, long number, BuffEffect effect = BuffEffect.None)
        {
            Logic = logic ?? throw new ArgumentNullException(nameof(logic));
            Number = number;
            Effect = effect;
        }

        /// <summary>Тип логики способности; у чисел баффа — логики баффа</summary>
        public Type Logic { get; }

        /// <summary>Эффект баффа; число не от баффа — <see cref="BuffEffect.None"/></summary>
        public BuffEffect Effect { get; }

        /// <summary>Число ×100</summary>
        public long Number { get; }

        /// <summary>Число для лога</summary>
        public override string ToString() => Effect == BuffEffect.None
            ? $"{Logic?.Name} = {Number}"
            : $"{Logic?.Name}/{Effect} = {Number}";
    }
}
