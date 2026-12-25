using System;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Sdk.ItemsSystem.Model;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>Строка цены эволюции: предмет и сколько его нужно</summary>
    [Serializable]
    internal sealed class StagePrice
    {
        [SerializeField, DbRecord(typeof(ItemModel), RecordTypes.MultiInstance), Tooltip("Чем платят.")]
        private string itemGuid;

        [SerializeField, Min(1), Tooltip("Сколько единиц.")]
        private int count = 1;

        /// <summary>Guid описания предмета</summary>
        internal string ItemGuid => itemGuid;

        /// <summary>Количество единиц</summary>
        internal int Count => count;
    }
}
