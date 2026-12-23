using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Слот-список пресета потребителя (баффа, способности): логики слотов в порядке слотов. Хранится полем пресета.
    /// Выбора логик по виду здесь нет; самопроверку вызывает пресет-владелец.
    /// </summary>
    [Serializable]
    public sealed partial class SlotList
    {
        [SerializeReference]
        private List<SlotLogic> slots = new();

        /// <summary>Логики слотов в порядке слотов</summary>
        public IReadOnlyList<SlotLogic> Slots => slots;
    }
}
