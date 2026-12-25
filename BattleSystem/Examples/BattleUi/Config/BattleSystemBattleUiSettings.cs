using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Extensions;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>Настройки показа боя — одни на проект: префаб окна поля и label списков «персонаж → префаб».</summary>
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

        [InfoBox("Label ассетов «персонаж → префаб пешки» (PrefabBinder). Список собирается один раз, на готовности " +
                 "базы: без него бой не начнётся.")]
        [SerializeField, AddressableLabel]
        private string pawnPrefabLabel = string.Empty;

        /// <summary>Префаб поля боя</summary>
        public GameObject View => view;

        /// <summary>Label ассетов «персонаж → префаб пешки» (<see cref="PrefabBinder"/>)</summary>
        public string PawnPrefabLabel => pawnPrefabLabel;

        /// <summary>Настройки показа боя: ассет ищется по типу один раз за сессию</summary>
        /// <exception cref="InvalidOperationException">Ассета нет или их несколько</exception>
        public static BattleSystemBattleUiSettings Load()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemBattleUiSettings>(out var problem);
            return settings != null ? settings : throw new InvalidOperationException(problem);
        }
    }
}
