using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.InventorySystem.Model;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.PlayerInventory.Settings
{
    /// <summary>
    /// Настройки инвентаря игрока — одни на проект: шаблон с ограничениями, политикой пачек и стартовым наполнением.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>).
    /// Имена типа и полей заморожены данными ассета.</item>
    /// <item>У игры свой инвентарь, шаблон она не меняет.</item>
    /// <item>Ограничения и политика действуют и на загруженную игру. Стартовое наполнение выдаётся один раз — когда
    /// инвентарь создаётся: в новой игре или при загрузке сохранения, где инвентаря ещё не было.</item>
    /// </list>
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemPlayerInventorySettings),
        menuName = "Vortex/Settings/Battle Player Inventory")]
    public sealed partial class BattleSystemPlayerInventorySettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета внутри Resources</summary>
        internal const string ResourcePath = "Settings/" + nameof(BattleSystemPlayerInventorySettings);

        [InfoBox("Ограничения и политика пачек действуют и на загруженную игру. Стартовое наполнение выдаётся один " +
                 "раз, при создании инвентаря, и кладётся без проверки ограничений.")]
        [SerializeField, InlineProperty, HideLabel]
        private Inventory template = new();

        /// <summary>Шаблон инвентаря. Только для копирования и чтения правил: состав у него не запрашивают</summary>
        internal Inventory Template => template;
    }
}
