using System;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Политика повторов в ассете настроек связи: максимум попыток, базовая пауза, множитель, максимальная
    /// пауза, разброс, учёт <c>Retry-After</c>, условия повтора. Отдаёт политику в виде данных ядра;
    /// значения проверяет конструктор <see cref="RetryPolicy"/>.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class RetryPolicyEntry
    {
        [SerializeField, Tooltip("Максимум попыток; первая попытка входит.")]
        private int maxAttempts = 3;

        [SerializeField, Tooltip("Пауза перед первым повтором, секунды.")]
        private float baseDelay = 1f;

        [SerializeField, Tooltip("Во сколько раз пауза растёт с каждым повтором.")]
        private float delayMultiplier = 2f;

        [SerializeField, Tooltip("Наибольшая пауза между попытками, секунды.")]
        private float maxDelay = 30f;

        [SerializeField, Tooltip("Случайный разброс паузы, доля 0…1.")]
        private float jitter = 0.2f;

        [SerializeField, Tooltip("Учитывать заголовок Retry-After из ответа сервера.")]
        private bool respectRetryAfter = true;

        [SerializeField, Tooltip("Итоги, после которых запрос повторяется.")]
        private RetryConditionEntry[] conditions =
        {
            new(QueryOutcome.Network),
            new(QueryOutcome.Timeout),
            new(408, 408),
            new(429, 429),
            new(500, 599)
        };

        /// <summary>Собрать политику ядра из значений этого элемента.</summary>
        internal RetryPolicy ToPolicy() => new(maxAttempts, baseDelay, delayMultiplier, maxDelay, jitter,
            respectRetryAfter, conditions.Select(condition => condition.ToCondition()));
    }
}
