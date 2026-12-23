using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Запись каталога видов обращения: ключ вида. Вид — данные: логики выбирают свои виды из каталога в пресете, без
    /// ссылки на код. «Можно менять» выводится из ключа: виды резерва основы (<see cref="CallKinds.Reserved"/>) —
    /// неизменяемые записи; их присутствие держит самопроверка ассета.
    /// </summary>
    [Serializable]
    public sealed class CallKindEntry
    {
        [SerializeField, HideLabel, EnableIf(nameof(Editable))]
        private string key;

        /// <summary>Запись каталога</summary>
        /// <param name="key">Ключ вида обращения</param>
        public CallKindEntry(string key) => this.key = key;

        /// <summary>Ключ вида обращения; сравнение — порядковое</summary>
        public string Key => key;

        /// <summary>Запись можно менять: вид не из резерва основы</summary>
        public bool Editable => !CallKinds.IsReserved(key);
    }
}
