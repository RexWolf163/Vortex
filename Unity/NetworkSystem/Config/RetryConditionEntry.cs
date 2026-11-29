using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Одно условие повтора в ассете настроек связи: вид, категория итога, диапазон HTTP-кодов.
    /// Отдаёт условие в виде данных ядра; значения проверяют фабрики <see cref="RetryCondition"/>.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class RetryConditionEntry
    {
        [SerializeField, Tooltip("Чем задано условие: категорией итога или диапазоном HTTP-кодов.")]
        private RetryConditionKind kind;

        [SerializeField, ShowIf("kind", RetryConditionKind.Outcome), ValueDropdown("$RetryOutcomes")]
        [Tooltip("Категория итога, после которой запрос повторяется.")]
        private QueryOutcome outcome;

        [SerializeField, ShowIf("kind", RetryConditionKind.StatusRange)]
        [Tooltip("Первый HTTP-код диапазона, 100–599.")]
        private int statusFrom;

        [SerializeField, ShowIf("kind", RetryConditionKind.StatusRange)]
        [Tooltip("Последний HTTP-код диапазона, включительно; для одного кода — тот же.")]
        private int statusTo;

        /// <summary>Пустое условие: значения задаются в инспекторе.</summary>
        public RetryConditionEntry()
        {
        }

        /// <summary>Условие по категории итога — для значений ассета по умолчанию.</summary>
        internal RetryConditionEntry(QueryOutcome outcome)
        {
            kind = RetryConditionKind.Outcome;
            this.outcome = outcome;
        }

        /// <summary>Условие по диапазону HTTP-кодов — для значений ассета по умолчанию.</summary>
        internal RetryConditionEntry(int statusFrom, int statusTo)
        {
            kind = RetryConditionKind.StatusRange;
            this.statusFrom = statusFrom;
            this.statusTo = statusTo;
        }

        /// <summary>Собрать условие ядра: по категории итога или по диапазону кодов — по виду.</summary>
        internal RetryCondition ToCondition() => kind == RetryConditionKind.Outcome
            ? RetryCondition.ForOutcome(outcome)
            : RetryCondition.ForStatusRange(statusFrom, statusTo);

#if UNITY_EDITOR
        // Категории итога, допустимые для условия повтора; список создаётся один раз.
        private static readonly ValueDropdownList<QueryOutcome> RetryOutcomeList = new()
        {
            { "Сеть", QueryOutcome.Network },
            { "Таймаут", QueryOutcome.Timeout }
        };

        // Источник выпадающего списка категорий итога. Существует только в редакторе: в билде инспектора нет.
        private ValueDropdownList<QueryOutcome> RetryOutcomes() => RetryOutcomeList;
#endif
    }
}
