using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика, которая работает под условиями: шансом, порогом здоровья цели. Сами условия — отдельные логики
    /// <see cref="LogicCondition"/> в слотах прямо над ней.
    /// </summary>
    public interface IConditionUser
    {
        /// <summary>Какие условия логика понимает; условие другого вида над ней — ошибка состава</summary>
        ConditionKinds AllowedConditions { get; }

        /// <summary>Без каких условий логика не работает; нет хоть одного — ошибка состава</summary>
        ConditionKinds RequiredConditions { get; }
    }
}
