using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Строка карты параметров наследника: ключ параметра, его вид, ключ ограничителя (только у ресурса) и признак
    /// «целые единицы». Ключи сравниваются порядково (Ordinal). Стартовых значений здесь нет — их даёт заполнение;
    /// проверка карты целиком — у самопроверки карты.
    /// </summary>
    [Serializable]
    public struct ParameterDefinition
    {
        [SerializeField, HorizontalGroup, HideLabel]
        private string key;

        [SerializeField, HorizontalGroup, HideLabel]
        private ParameterKind kind;

        [SerializeField, HorizontalGroup, HideLabel, ShowIf(nameof(IsResource))]
        private string limiterKey;

        [SerializeField, HorizontalGroup, LabelText("Целые")]
        private bool wholeUnits;

        /// <summary>Строка карты</summary>
        /// <param name="key">Ключ параметра</param>
        /// <param name="kind">Вид параметра</param>
        /// <param name="limiterKey">Ключ ограничителя — только у ресурса, иначе null</param>
        /// <param name="wholeUnits">Итог пересчёта округляется до целых единиц</param>
        public ParameterDefinition(string key, ParameterKind kind, string limiterKey, bool wholeUnits)
        {
            this.key = key;
            this.kind = kind;
            this.limiterKey = limiterKey;
            this.wholeUnits = wholeUnits;
        }

        /// <summary>Ключ параметра — постоянный идентификатор</summary>
        public string Key => key;

        /// <summary>Вид параметра</summary>
        public ParameterKind Kind => kind;

        /// <summary>Ключ ограничителя ресурса; у остальных видов не используется</summary>
        public string LimiterKey => limiterKey;

        /// <summary>Итог пересчёта округляется до целых единиц</summary>
        public bool WholeUnits => wholeUnits;

        /// <summary>Параметр — ресурс</summary>
        public bool IsResource => kind == ParameterKind.Resource;

        /// <summary>У параметра есть чистое значение: у обычного и ограничителя; у ресурса — нет</summary>
        public bool HasPure => !IsResource;
    }
}
