using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.EnemySquads.Model
{
    /// <summary>Участник отряда противника: из какого описания персонажа и какого уровня его создать.</summary>
    [Serializable]
    internal sealed class EnemySquadMember
    {
        [SerializeField, DbRecord(typeof(ExampleCharacterDefinition), RecordTypes.Singleton),
         Tooltip("Какой персонаж.")]
        private string character;

        [SerializeField, Min(1), Tooltip("Уровень, не меньше 1.")]
        private int level = 1;

        /// <summary>Guid описания персонажа в Database</summary>
        internal string CharacterGuid => character;

        /// <summary>Уровень</summary>
        internal int Level => level;
    }
}
