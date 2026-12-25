using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Examples.Character.Logics;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Character.Settings
{
    /// <summary>
    /// Настройки пакета персонажей — одни на проект: ключи классов, формула роста характеристик, коэффициент здоровья,
    /// врождённые черты и стартовые баффы.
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
        /// <summary>Наименьший коэффициент здоровья</summary>
        internal const int MinHealthCoefficient = 1;

        [SerializeField, Tooltip("Ключи классов персонажей. Непустой список без пустых строк и повторов; регистр " +
                                 "важен. Переименованный класс нужно выбрать заново в пресетах персонажей.")]
        private List<string> classes = new() { "Soldier", "Guardian", "Trikster", "Support", "Heal", "Mage" };

        [SerializeReference, InlineProperty, Tooltip("Формула роста — одна на все характеристики; обязательна.")]
        private GrowthFormula growthFormula = new LinearGrowthFormula();

        [SerializeField, Min(MinHealthCoefficient), Tooltip("Сколько здоровья даёт единица характеристики «Здоровье»: " +
                                                            "4 — характеристика 10 это 40 здоровья. Не меньше 1.")]
        private int healthCoefficient = 4;

        [SerializeField, DbRecord(typeof(InnateTraitDefinition), RecordTypes.Singleton),
         Tooltip("Врождённые черты всех персонажей, героев и мобов. Без пустых строк и повторов; может быть пустым.")]
        private List<string> innateTraits = new();

        [SerializeField, DbRecord(typeof(BuffDefinition), RecordTypes.Singleton),
         Tooltip("Баффы, с которыми каждый персонаж, герой и моб, начинает бой. Без пустых строк и повторов; может быть " +
                 "пустым. Бафф, которому силу передаёт способность, сюда не подходит: бой остановится на старте.")]
        private List<string> startBuffs = new();

        /// <summary>Ключи классов в порядке настройки</summary>
        internal IReadOnlyList<string> Classes => classes;

        /// <summary>Формула роста; <c>null</c> — слот пуст или тип не найден</summary>
        internal GrowthFormula GrowthFormula => growthFormula;

        /// <summary>Формула роста задана: слот заполнен и тип формулы найден</summary>
        internal bool HasGrowthFormula => growthFormula != null;

        /// <summary>Сколько здоровья даёт единица характеристики «Здоровье»</summary>
        internal int HealthCoefficient => healthCoefficient;

        /// <summary>Коэффициент здоровья допустим: не меньше 1</summary>
        internal bool HasValidHealthCoefficient => healthCoefficient >= MinHealthCoefficient;

        /// <summary>Guid врождённых черт в порядке настройки — одни на всех персонажей</summary>
        internal IReadOnlyList<string> InnateTraits => innateTraits;

        /// <summary>Guid стартовых баффов в порядке настройки — одни на всех персонажей</summary>
        internal IReadOnlyList<string> StartBuffs => startBuffs;
    }
}
