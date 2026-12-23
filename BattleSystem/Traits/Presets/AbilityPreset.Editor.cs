#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Редакторная часть пресета способности: меню создания; слоты проверки и плана запуска — в правила пресета
    /// (заданы, самопроверка стратегии, заявленные ключи полей) и в сверку переноса
    /// </summary>
    [CreateAssetMenu(fileName = "AbilityTrait", menuName = "Database/Battle/Ability Trait")]
    public sealed partial class AbilityPreset
    {
        /// <summary>Обязательные слоты проверки и плана запуска</summary>
        private protected override void CollectStrategies(List<StrategySlot> strategies)
        {
            strategies.Add(new StrategySlot(nameof(launchCheck), launchCheck));
            strategies.Add(new StrategySlot(nameof(launchPlan), launchPlan));
        }

        /// <summary>Перенос стратегий проверки и плана запуска</summary>
        private protected override void CheckRecordTransfer(List<SelfCheckIssue> issues, AbilityDefinition record)
        {
            TraitPresetRules.CheckStrategyTransfer(issues, nameof(launchCheck), launchCheck, record.LaunchCheck);
            TraitPresetRules.CheckStrategyTransfer(issues, nameof(launchPlan), launchPlan, record.LaunchPlan);
        }
    }
}
#endif
