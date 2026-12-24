using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Examples.Character.Logics;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.Character.Settings
{
    /// <summary>
    /// Настройки пакета персонажей — одни на проект: ключи классов и формула роста характеристик.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>).
    /// Имена типа и полей заморожены данными ассета.</item>
    /// <item>В игре настройки не меняются. Содержимое закрыто: другим пакетам доступны только операции персонажа.</item>
    /// <item>Формулу ассет только хранит и отдаёт, но не вызывает.</item>
    /// <item>Список классов нужен редактору: расчёты персонажа его не читают, и ошибка в списке игру не
    /// останавливает.</item>
    /// </list>
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemCharacterSettings), menuName = "Vortex/Settings/Battle Character")]
    public sealed partial class BattleSystemCharacterSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета внутри Resources</summary>
        internal const string ResourcePath = "Settings/" + nameof(BattleSystemCharacterSettings);

        [SerializeField, Tooltip("Ключи классов персонажей. Непустой список без пустых строк и повторов; регистр " +
                                 "важен. Переименованный класс нужно выбрать заново в пресетах персонажей.")]
        private List<string> classes = new() { "Soldier", "Guardian", "Trikster", "Support", "Heal", "Mage" };

        [SerializeReference, InlineProperty, Tooltip("Формула роста — одна на все характеристики; обязательна.")]
        private GrowthFormula growthFormula = new LinearGrowthFormula();

        /// <summary>Ключи классов в порядке настройки</summary>
        internal IReadOnlyList<string> Classes => classes;

        /// <summary>Формула роста; <c>null</c> — слот пуст или тип не найден</summary>
        internal GrowthFormula GrowthFormula => growthFormula;

        /// <summary>Формула роста задана: слот заполнен и тип формулы найден</summary>
        internal bool HasGrowthFormula => growthFormula != null;
    }
}
