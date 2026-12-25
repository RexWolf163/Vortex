using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Inventory.Model
{
    /// <summary>
    /// Локальный инвентарь боя: сколько каких предметов игрок потратил в этом бою. Настоящий инвентарь до конца боя не
    /// меняется.
    /// </summary>
    /// <remarks>
    /// Хранится расход, а не копия предметов: сам запас остаётся в инвентаре игрока. Расширение должно стоять в списке
    /// расширений боя в его настройках. На каждый бой — новое, поэтому бой, начатый заново, начинается без расхода. Имя
    /// типа, пространство имён, сборка и имя свойства — формат сохранения: не менять.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class BattleInventory : IBattleExtension
    {
        /// <summary>Расход: идентификатор пресета предмета → сколько единиц потрачено</summary>
        [IsPOCO]
        internal Dictionary<string, long> Spent { get; private set; } = new();
    }
}
