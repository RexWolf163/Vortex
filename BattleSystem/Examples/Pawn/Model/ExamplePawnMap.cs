using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.Pawn.Model
{
    /// <summary>
    /// Постоянный состав волновых параметров боевой пешки образца: девять строк карты по ключам
    /// <see cref="ExampleParameterKeys"/>. Значений здесь нет — их даёт рождение или загрузка; значения в моменте — не
    /// строки карты, а свободные параметры пешки. Проверку карты делает конструктор <see cref="BasePawn"/>.
    /// </summary>
    internal static class ExamplePawnMap
    {
        /// <summary>Строки карты в постоянном порядке; «целые» — итог пересчёта округляется до целых единиц</summary>
        internal static readonly IReadOnlyList<ParameterDefinition> Definitions = Array.AsReadOnly(new[]
        {
            new ParameterDefinition(ExampleParameterKeys.Hp, ParameterKind.Resource, ExampleParameterKeys.HpMax, true),
            new ParameterDefinition(ExampleParameterKeys.HpMax, ParameterKind.Limiter, null, true),
            new ParameterDefinition(ExampleParameterKeys.Mana, ParameterKind.Resource, ExampleParameterKeys.ManaMax, true),
            new ParameterDefinition(ExampleParameterKeys.ManaMax, ParameterKind.Limiter, null, true),
            new ParameterDefinition(ExampleParameterKeys.Attack, ParameterKind.Ordinary, null, true),
            new ParameterDefinition(ExampleParameterKeys.Ability, ParameterKind.Ordinary, null, true),
            new ParameterDefinition(ExampleParameterKeys.Luck, ParameterKind.Ordinary, null, false),
            new ParameterDefinition(ExampleParameterKeys.Speed, ParameterKind.Ordinary, null, true),
            new ParameterDefinition(ExampleParameterKeys.Countdown, ParameterKind.Ordinary, null, true)
        });
    }
}
