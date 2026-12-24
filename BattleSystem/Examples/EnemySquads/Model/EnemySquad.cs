using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.EnemySquads.Model
{
    /// <summary>
    /// Отряд противника: ключ и участники по порядку. Место участника на поле не хранится: его выводит из порядка и
    /// числа участников тот, кто расставляет пешки.
    /// </summary>
    [Serializable, ClassLabel("$Label")]
    internal sealed class EnemySquad
    {
        [SerializeField, Tooltip("Ключ, по которому отряд вызывают. Не повторяется; регистр важен.")]
        private string key;

        [SerializeField, Tooltip("Участники по порядку. Не больше, чем пешек на стороне в настройках боя.")]
        private EnemySquadMember[] members = new EnemySquadMember[0];

        /// <summary>Ключ отряда</summary>
        internal string Key => key;

        /// <summary>Участники по порядку</summary>
        internal IReadOnlyList<EnemySquadMember> Members => members;

        private string Label() => string.IsNullOrEmpty(key) ? "(без ключа)" : $"{key} ({members.Length})";
    }
}
