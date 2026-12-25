using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>
    /// Отряд в данных игры: герои игрока в порядке выдачи. Создаётся пустым вместе с игрой и сохраняется с ней.
    /// </summary>
    [Preserve]
    internal sealed class SquadData : GameModel.IGameData
    {
        /// <summary>Герои; пишет только контроллер отряда и загрузка</summary>
        [IsPOCO]
        internal List<SquadHero> Heroes { get; private set; } = new();
    }
}
