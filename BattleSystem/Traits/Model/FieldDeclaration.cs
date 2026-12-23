using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Объявление управляемого поля черты в пресете: непрозрачный ключ и стартовое значение. Смысл поля (стек,
    /// длительность, сила) задаёт конкретика; ключи сравниваются порядково (Ordinal). Уникальность ключей в пресете
    /// проверяет самопроверка пресета; значения в рантайме здесь нет — его держит поле экземпляра черты.
    /// </summary>
    [Serializable]
    public struct FieldDeclaration
    {
        [SerializeField, HorizontalGroup, HideLabel]
        private string key;

        [SerializeField, HorizontalGroup, HideLabel, SuffixLabel("×100", true)]
        private long startValue;

        /// <summary>Объявление поля</summary>
        /// <param name="key">Ключ поля</param>
        /// <param name="startValue">Стартовое значение, фиксированная точка ×100</param>
        public FieldDeclaration(string key, long startValue)
        {
            this.key = key;
            this.startValue = startValue;
        }

        /// <summary>Ключ поля — непрозрачный, сравнение порядковое</summary>
        public string Key => key;

        /// <summary>Стартовое значение, фиксированная точка ×100</summary>
        public long StartValue => startValue;
    }
}
