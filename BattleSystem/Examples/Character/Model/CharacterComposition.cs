using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Состав персонажа: рост шести характеристик, обычная атака, остальные способности и расширения. Переносится из
    /// пресета в описание целиком, одним свойством.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Содержимое закрыто от внешнего кода намеренно: готовые значения характеристик и открытые способности отдаёт
    /// персонаж, полный список способностей и расширения — описание.</item>
    /// <item>Перенос копирует состав глубоко, вместе с закрытыми полями. <c>ReadOnlyCollection</c> в полях недопустима:
    /// её копия станет <c>null</c>.</item>
    /// <item>Границы значений проверяет самопроверка пресета, не сам состав.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// <item>Новая характеристика — это ещё выбор роста по ключу в контроллере персонажа и строка в списке
    /// характеристик инспектора: без строки она молча останется без проверки и показа.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public sealed class CharacterComposition
    {
        [SerializeField, Tooltip("Рост характеристики «Здоровье»; K не меньше 1. Максимум здоровья в бою — её " +
                                 "значение, умноженное на коэффициент здоровья из настроек персонажей.")]
        private CharacterGrowth health = new();

        [SerializeField, Tooltip("Рост максимума маны.")]
        private CharacterGrowth mana = new();

        [SerializeField, Tooltip("Рост атаки.")]
        private CharacterGrowth attack = new();

        [SerializeField, Tooltip("Рост силы способностей.")]
        private CharacterGrowth abilityPower = new();

        [SerializeField, Tooltip("Рост удачи.")]
        private CharacterGrowth luck = new();

        [SerializeField, Tooltip("Рост скорости.")]
        private CharacterGrowth speed = new();

        [SerializeField, DbRecord(typeof(AbilityDefinition), RecordTypes.Singleton),
         Tooltip("Обычная атака: обязательна, открыта с первого уровня.")]
        private string basicAttack;

        [SerializeField, Tooltip("Способности кроме обычной атаки и уровни, с которых они открыты.")]
        private List<CharacterAbility> extraAbilities = new();

        [SerializeReference, Tooltip("Данные других пакетов; каждого типа — не больше одного.")]
        private List<CharacterPresetExtension> extensions = new();

        /// <summary>Рост характеристики «Здоровье», без коэффициента здоровья</summary>
        internal CharacterGrowth Health => health;

        /// <summary>Рост максимума маны</summary>
        internal CharacterGrowth Mana => mana;

        /// <summary>Рост атаки</summary>
        internal CharacterGrowth Attack => attack;

        /// <summary>Рост силы способностей</summary>
        internal CharacterGrowth AbilityPower => abilityPower;

        /// <summary>Рост удачи</summary>
        internal CharacterGrowth Luck => luck;

        /// <summary>Рост скорости</summary>
        internal CharacterGrowth Speed => speed;

        /// <summary>Guid описания обычной атаки</summary>
        internal string BasicAttack => basicAttack;

        /// <summary>Способности кроме обычной атаки, в порядке пресета</summary>
        internal IReadOnlyList<CharacterAbility> ExtraAbilities => extraAbilities;

        /// <summary>Расширения; элемент потерянного типа — <c>null</c></summary>
        internal IReadOnlyList<CharacterPresetExtension> Extensions => extensions;
    }
}
