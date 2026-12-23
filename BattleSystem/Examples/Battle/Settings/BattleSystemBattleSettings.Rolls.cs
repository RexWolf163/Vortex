using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Броски боя в настройках: логика броска, режим случайности и отладочное зерно.
    /// </summary>
    public sealed partial class BattleSystemBattleSettings
    {
        [SerializeReference, InlineProperty, Tooltip("Логика броска;ровно одна, обязательна.")]
        private RollLogic rollLogic;

        [SerializeField, InfoBox("$RandomModeInfo"),
         Tooltip("Откуда берётся зерно на старте боя и при загрузке из сохранения.")]
        private BattleRandomMode randomMode = BattleRandomMode.Normal;

        [SerializeField, ShowIf(nameof(randomMode), BattleRandomMode.Debug),
         Tooltip("Зерно нового боя; действует только в режиме Debug.")]
        private int debugSeed;

        /// <summary>Логика броска; null — слот пуст или тип не найден</summary>
        internal RollLogic RollLogic => rollLogic;

        /// <summary>Режим случайности</summary>
        internal BattleRandomMode RandomMode => randomMode;

        /// <summary>Зерно нового боя в отладочном режиме</summary>
        internal int DebugSeed => debugSeed;

        /// <summary>Слот логики броска заполнен</summary>
        internal bool HasRollLogic => rollLogic != null;
    }
}
