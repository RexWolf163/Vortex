using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Строка таблицы «доменный ключ → уровень» ассета настроек ядра: уровень доменного факта субпакета.
    /// </summary>
    [Serializable]
    public struct DomainLevelEntry
    {
        [SerializeField, HorizontalGroup, HideLabel]
        private string key;

        [SerializeField, HorizontalGroup, HideLabel]
        private FactLevel level;

        /// <summary>Доменный ключ (сравнение — порядковое)</summary>
        public string Key => key;

        /// <summary>Уровень доменного факта</summary>
        public FactLevel Level => level;
    }
}
