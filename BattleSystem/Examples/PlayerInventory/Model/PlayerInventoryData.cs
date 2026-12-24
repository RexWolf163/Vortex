using UnityEngine.Scripting;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.InventorySystem.Model;

namespace Vortex.BattleSystem.Examples.PlayerInventory.Model
{
    /// <summary>
    /// Инвентарь игрока в данных игры: один на игру, сохраняется вместе с ней.
    /// </summary>
    /// <remarks>
    /// Модуль создаётся пустым и в новой игре, и перед загрузкой. В сохранение идёт только состав инвентаря, ограничения
    /// приходят из настроек.
    /// </remarks>
    [Preserve]
    internal sealed class PlayerInventoryData : GameModel.IGameData
    {
        /// <summary>Инвентарь; <c>null</c> — ещё не создан и в сохранении его не было</summary>
        [IsPOCO]
        internal Inventory Inventory { get; set; }
    }
}
