#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Редакторная часть пресета баффа: меню создания; список сверки новичка — в правила пресета с ролью «сверка»
    /// (не пуст, только реакции черты на кадр «наложение») и в сверку переноса
    /// </summary>
    [CreateAssetMenu(fileName = "BuffTrait", menuName = "Database/Battle/Buff Trait")]
    public sealed partial class BuffPreset
    {
        /// <summary>Список сверки новичка с ролью «сверка»</summary>
        private protected override void CollectSlotLists(List<RoledSlotList> lists) =>
            lists.Add(new RoledSlotList(nameof(newcomerCheck), newcomerCheck, TraitSlotRole.NewcomerCheck));

        /// <summary>Перенос списка сверки новичка</summary>
        private protected override void CheckRecordTransfer(List<SelfCheckIssue> issues, BuffDefinition record) =>
            TraitPresetRules.CheckListTransfer(issues, nameof(newcomerCheck), newcomerCheck, record.NewcomerCheck);
    }
}
#endif
