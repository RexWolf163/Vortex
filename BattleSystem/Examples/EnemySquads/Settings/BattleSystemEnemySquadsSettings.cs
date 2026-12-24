using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.EnemySquads.Model;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.EnemySquads.Settings
{
    /// <summary>Настройки отрядов противника — одни на проект: список отрядов.</summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>). Имена
    /// типа и полей заморожены данными ассета.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemEnemySquadsSettings),
        menuName = "Vortex/Settings/Battle Enemy Squads")]
    public sealed partial class BattleSystemEnemySquadsSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета внутри Resources</summary>
        internal const string ResourcePath = "Settings/" + nameof(BattleSystemEnemySquadsSettings);

        [SerializeField, Tooltip("Отряды противника. Ключи не повторяются.")]
        private EnemySquad[] squads = new EnemySquad[0];

        /// <summary>Отряд по ключу; регистр важен</summary>
        /// <param name="key">Ключ отряда</param>
        /// <returns><c>null</c> — отряда с таким ключом нет</returns>
        internal EnemySquad Find(string key)
        {
            foreach (var squad in squads)
                if (string.Equals(squad.Key, key, StringComparison.Ordinal))
                    return squad;
            return null;
        }
    }
}
