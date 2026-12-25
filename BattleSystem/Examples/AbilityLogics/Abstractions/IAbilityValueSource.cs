using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика способности, у которой есть числа для показа: урон, шанс, доля, цена. Каждая называет только свои.
    /// </summary>
    /// <remarks>
    /// Спрашивают вне волн и вне боя тоже: только чтение — без броска и записи. Цель неизвестна, поэтому число
    /// зависит лишь от настройки логики и владельца способности.
    /// </remarks>
    public interface IAbilityValueSource
    {
        /// <summary>Назвать свои числа</summary>
        /// <param name="ability">Способность; её владелец — пешка образца</param>
        /// <param name="values">Числа — дописывать в конец</param>
        void CollectValues(TraitInstance ability, List<AbilityValue> values);
    }
}
