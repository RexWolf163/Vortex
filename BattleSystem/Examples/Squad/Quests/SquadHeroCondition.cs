using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Squad.Controllers;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.Quests;
using Vortex.Sdk.Quests.Conditions;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Squad.Quests
{
    /// <summary>
    /// Условие: в отряде есть герой на выбранной ступени или выше, уровнем не ниже заданного. Более низкая ступень того
    /// же героя не подходит.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Годится и для квестов, и для условий эволюции. В квестах перепроверяется по общему событию данных
    /// игры.</item>
    /// <item>Уровень сравнивается с текущей ступенью героя: после эволюции он снова первый.</item>
    /// <item>Имена типа и полей заморожены данными.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class SquadHeroCondition : QuestConditionLogic
    {
        [SerializeField, DbRecord(typeof(ExampleCharacterDefinition), RecordTypes.Singleton),
         Tooltip("Ступень героя; ступени выше тоже подходят.")]
        private string characterGuid;

        [SerializeField, Min(1), Tooltip("Наименьший уровень героя; 1 — любой.")]
        private int minLevel = 1;

        /// <summary>Есть ли такой герой сейчас</summary>
        public override bool Check() => SquadController.HasHero(characterGuid, minLevel);

        /// <summary>Перепроверять по общему событию данных игры</summary>
        public override void InitListeners() => QuestController.SetListener(GameController.Instance, this);

        /// <summary>Больше не перепроверять</summary>
        public override void DisposeListeners() => QuestController.RemoveListener(this);
    }
}
