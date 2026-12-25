using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>Настройки показа боя — одни на проект: префаб окна поля и списки «персонаж → префаб пешки».</summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>). Имена
    /// типа и полей заморожены данными ассета.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemBattleUiSettings), menuName = "Vortex/Settings/Battle UI")]
    public sealed partial class BattleSystemBattleUiSettings : ScriptableObject, ICoreAsset
    {
        [InfoBox("Префаб поля боя: создаётся в окне боя при его открытии.")]
        [SerializeField]
        private GameObject view;

        [InfoBox("Списки «персонаж → префаб пешки» (PrefabBinder): у персонажа не из этих списков пешки нет, и бой с ним " +
                 "не начнётся. Сами префабы загружаются по требованию.")]
        [SerializeField]
        private PrefabBinder[] pawnBinders = new PrefabBinder[0];

        /// <summary>Префаб поля боя</summary>
        public GameObject View => view;

        /// <summary>Списки «персонаж → префаб пешки»</summary>
        public PrefabBinder[] PawnBinders => pawnBinders;

        /// <summary>Настройки показа боя: ассет ищется по типу один раз за сессию</summary>
        /// <exception cref="InvalidOperationException">Ассета нет или их несколько</exception>
        public static BattleSystemBattleUiSettings Load()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemBattleUiSettings>(out var problem);
            return settings != null ? settings : throw new InvalidOperationException(problem);
        }
    }
}
