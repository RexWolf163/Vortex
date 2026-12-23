using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Ряд шкалы приоритетов реакций: ключ диапазона и значение (номер × 100). Диапазоны — подсказка для вёрстки, а не
    /// рамка: логика хранит своё число. «Можно менять» выводится из ключа: ряды эффектов и валидатора
    /// (<see cref="PriorityBandKeys.IsReserved"/>) неизменяемы; их значения и присутствие держит самопроверка ассета.
    /// Значений шкалы по умолчанию здесь нет — их задаёт ассет настроек основы.
    /// </summary>
    [Serializable]
    public sealed class PriorityBand
    {
        [SerializeField, HorizontalGroup, HideLabel, EnableIf(nameof(Editable))]
        private string key;

        [SerializeField, HorizontalGroup, HideLabel, EnableIf(nameof(Editable))]
        private int value;

        /// <summary>Ряд шкалы</summary>
        /// <param name="key">Ключ диапазона</param>
        /// <param name="value">Значение: номер × 100</param>
        public PriorityBand(string key, int value)
        {
            this.key = key;
            this.value = value;
        }

        /// <summary>Ключ диапазона</summary>
        public string Key => key;

        /// <summary>Значение: номер × 100; реакции идут по убыванию</summary>
        public int Value => value;

        /// <summary>Ряд можно менять: не ряд эффектов и не ряд валидатора</summary>
        public bool Editable => !PriorityBandKeys.IsReserved(key);
    }
}
