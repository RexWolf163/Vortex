using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Traits.Settings
{
    /// <summary>
    /// Настройки разработчика пакета черт — одни на проект: предел шагов запуска способности.
    /// </summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>) — имя
    /// типа заморожено. В рантайме не меняется; читает его только контроллер настроек пакета. Нет ассета или предел меньше
    /// 0 — громкий отказ при первом обращении.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemTraitsSettings), menuName = "Vortex/Settings/Battle Traits")]
    public sealed partial class BattleSystemTraitsSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета внутри Resources</summary>
        public const string ResourcePath = "Settings/" + nameof(BattleSystemTraitsSettings);

        /// <summary>Предел шагов запуска по умолчанию</summary>
        public const int DefaultMaxLaunchSteps = 64;

        [SerializeField, InfoBox("@maxLaunchSteps == 0 ? \"Предела нет: закончить запуск — забота плана.\" : " +
                                 "\"Запуск ставит не больше \" + maxLaunchSteps + \" шагов; сверх — «оборван».\"")]
        private int maxLaunchSteps = DefaultMaxLaunchSteps;

        /// <summary>
        /// Предел шагов запуска: сколько шагов один запуск способности может поставить; 0 — предела нет; по умолчанию
        /// <see cref="DefaultMaxLaunchSteps"/>
        /// </summary>
        public int MaxLaunchSteps => maxLaunchSteps;

        /// <summary>Предел шагов допустим: не меньше 0</summary>
        /// <param name="value">Значение</param>
        internal static bool IsValidMaxLaunchSteps(int value) => value >= 0;
    }
}
