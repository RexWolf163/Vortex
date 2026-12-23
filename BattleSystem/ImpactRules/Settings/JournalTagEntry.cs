using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Запись словаря тегов журнала кадра: ключ тега. Словарь надстраивает потребитель; смысл несистемных тегов и
    /// работа с ними — внешний уровень. «Можно менять» выводится из ключа: системные теги основы
    /// (<see cref="JournalTags.SystemTags"/>) — неизменяемые записи; их присутствие держит самопроверка ассета.
    /// </summary>
    [Serializable]
    public sealed class JournalTagEntry
    {
        [SerializeField, HideLabel, EnableIf(nameof(Editable))]
        private string key;

        /// <summary>Запись словаря</summary>
        /// <param name="key">Ключ тега</param>
        public JournalTagEntry(string key) => this.key = key;

        /// <summary>Ключ тега; сравнение — порядковое</summary>
        public string Key => key;

        /// <summary>Запись можно менять: тег не системный</summary>
        public bool Editable => !JournalTags.IsSystem(key);
    }
}
