using System.Collections.Generic;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика, которая работает только с определёнными видами обращения в настройке. Сама логика их называет, а сверяет
    /// настройку <see cref="Controllers.LogicRequirementController"/>.
    /// </summary>
    internal interface IAnsweredKindsRequirement
    {
        /// <summary>Виды обращения, которые должны быть выбраны, — ровно эти; пустой список — ни одного</summary>
        IReadOnlyList<string> RequiredKinds { get; }
    }
}
