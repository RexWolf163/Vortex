using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>
    /// Ступень героя — расширение пресета персонажа: предел уровня, кем герой становится дальше, при каких условиях и
    /// за какую цену. Без него персонажа в отряд не берут; мобам оно не нужно.
    /// </summary>
    /// <remarks>
    /// Имена типа и полей заморожены данными пресетов: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class HeroStage : CharacterPresetExtension
    {
        [SerializeField, Min(1), Tooltip("Выше этого уровня герой на ступени не растёт; опыт копится дальше.")]
        private int maxLevel = 1;

        [SerializeField, DbRecord(typeof(ExampleCharacterDefinition), RecordTypes.Singleton),
         Tooltip("Кем герой становится. Пусто — ступень последняя.")]
        private string nextStage;

        [SerializeField, Tooltip("Когда эволюция доступна. Без условий — всегда.")]
        private OneShotConditions conditions = new();

        [SerializeField, Tooltip("Чем платят за эволюцию. Пусто — бесплатно.")]
        private StagePrice[] price = new StagePrice[0];

        /// <summary>Что задаёт расширение</summary>
        public override string Description => string.IsNullOrEmpty(nextStage)
            ? $"Ступень героя: уровень до {maxLevel}, ступень последняя."
            : $"Ступень героя: уровень до {maxLevel}, дальше — эволюция. Условий — {conditions.Conditions.Count}, " +
              $"строк цены — {price.Length}.";

        /// <summary>Предел уровня</summary>
        internal int MaxLevel => maxLevel;

        /// <summary>Guid описания следующей ступени; пусто — ступень последняя</summary>
        internal string NextStage => nextStage;

        /// <summary>Условия эволюции; проверяются только по вызову</summary>
        internal OneShotConditions Conditions => conditions;

        /// <summary>Цена эволюции; один предмет может стоять в нескольких строках</summary>
        internal IReadOnlyList<StagePrice> Price => price;
    }
}
