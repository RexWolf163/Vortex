using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Squad.Abstractions;
using Vortex.BattleSystem.Examples.Squad.Logics;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.Squad.Settings
{
    /// <summary>Настройки отряда — одни на проект: формула опыта.</summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>). Имена
    /// типа и поля заморожены данными ассета.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemSquadSettings), menuName = "Vortex/Settings/Battle Squad")]
    public sealed partial class BattleSystemSquadSettings : ScriptableObject, ICoreAsset
    {
        [SerializeReference, InlineProperty,
         Tooltip("Сколько опыта нужно для каждого уровня — одна формула на всех героев; обязательна.")]
        private ExperienceFormula experienceFormula = new SteppedExperienceFormula();

        /// <summary>Формула опыта; <c>null</c> — слот пуст или тип не найден</summary>
        internal ExperienceFormula ExperienceFormula => experienceFormula;
    }
}
