using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battlefields.Model;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.Battlefields.Settings
{
    /// <summary>Настройки полей боя — одни на проект: список полей.</summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>). Имена
    /// типа и полей заморожены данными ассета.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemBattlefieldsSettings),
        menuName = "Vortex/Settings/Battle Battlefields")]
    public sealed partial class BattleSystemBattlefieldsSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета внутри Resources</summary>
        internal const string ResourcePath = "Settings/" + nameof(BattleSystemBattlefieldsSettings);

        [SerializeField, Tooltip("Поля боя. Ключи не повторяются.")]
        private Battlefield[] battlefields = new Battlefield[0];

        /// <summary>Поле по ключу; регистр важен</summary>
        /// <param name="key">Ключ поля</param>
        /// <returns><c>null</c> — поля с таким ключом нет</returns>
        internal Battlefield Find(string key)
        {
            foreach (var battlefield in battlefields)
                if (string.Equals(battlefield.Key, key, StringComparison.Ordinal))
                    return battlefield;
            return null;
        }
    }
}
