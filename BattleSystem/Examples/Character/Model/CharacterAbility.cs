using System;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Строка списка способностей персонажа: guid описания способности в Database и уровень, с которого она открыта.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Открыта ли способность сейчас, строка не решает: она не знает уровня персонажа.</item>
    /// <item>Бафф выбрать нельзя: в инспекторе видны только способности.</item>
    /// <item>Границы (способность задана, уровень не меньше 1) проверяет самопроверка пресета, не сама строка.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public sealed class CharacterAbility
    {
        [SerializeField, DbRecord(typeof(AbilityDefinition), RecordTypes.Singleton), Tooltip("Какая способность.")]
        private string abilityGuid;

        [SerializeField, Tooltip("С какого уровня персонажа она открыта; не меньше 1.")]
        private int openLevel = 1;

        /// <summary>Пустая строка — для инспектора и глубокого копирования описания персонажа</summary>
        public CharacterAbility()
        {
        }

        /// <summary>Готовая строка</summary>
        /// <param name="abilityGuid">Guid описания способности</param>
        /// <param name="openLevel">Уровень, с которого она открыта</param>
        internal CharacterAbility(string abilityGuid, int openLevel)
        {
            this.abilityGuid = abilityGuid;
            this.openLevel = openLevel;
        }

        /// <summary>Guid описания способности в Database</summary>
        public string AbilityGuid => abilityGuid;

        /// <summary>Уровень персонажа, с которого способность открыта</summary>
        public int OpenLevel => openLevel;
    }
}
