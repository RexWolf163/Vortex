using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Строка таблицы «вид факта → уровень» ассета настроек ядра. Вид <see cref="FactKind.DomainFact"/> в таблице не
    /// стоит — его уровень задаёт таблица доменных ключей.
    /// </summary>
    [Serializable]
    public struct FactLevelEntry
    {
        [SerializeField, HorizontalGroup, HideLabel]
        private FactKind kind;

        [SerializeField, HorizontalGroup, HideLabel]
        private FactLevel level;

        /// <summary>Вид факта</summary>
        public FactKind Kind => kind;

        /// <summary>Уровень вида</summary>
        public FactLevel Level => level;
    }
}
