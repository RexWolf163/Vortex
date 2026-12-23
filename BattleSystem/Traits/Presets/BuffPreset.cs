using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Пресет баффа: общая часть черты и обязательный слот-список реакций сверки новичка (виды кадра — только
    /// «наложение»; верный приоритет относительно прочих реакций — забота вёрстки).
    /// </summary>
    public sealed partial class BuffPreset : TraitPreset<BuffDefinition>
    {
        [SerializeField, Tooltip("Сверка новичка: реакции черты на корневой кадр наложения своей пешки.")]
        private SlotList newcomerCheck = new();

        /// <summary>Слот-список реакций сверки новичка</summary>
        public SlotList NewcomerCheck => newcomerCheck;
    }
}
