#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Правило мока: условие отбора попыток (маска адреса, фильтр метода) и сценарий ответа на них
    /// (последовательность реакций, процент случайных отказов); идентификатор для подкрутки и признак
    /// «включено по умолчанию».
    /// </summary>
    /// <remarks>
    /// Только данные. Сопоставление маски и метода, выбор реакции по номеру попытки, случайный отказ
    /// и проверку полей выполняет драйвер; действует ли правило с учётом подкрутки — тоже он.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class MockRule
    {
        [SerializeField, Tooltip("Идентификатор правила: по нему к правилу обращается панель мока. " +
                                 "Непустой и уникальный среди правил.")]
        private string id;

        [SerializeField, Tooltip("Включено ли правило, пока его не переключила панель мока; " +
                                 "сброс подкрутки возвращает это значение.")]
        private bool enabledByDefault = true;

        [SerializeReference, Tooltip("Маска адреса. Вид маски выбирается в поле; проверка строки — в самой маске.")]
        private Mask mask;

        [SerializeField, Tooltip("Какие HTTP-методы ловит правило: любой или ровно один.")]
        private MockMethodFilterMode methodFilter;

        [SerializeField, ShowIf(nameof(methodFilter), MockMethodFilterMode.Exact)]
        [Tooltip("HTTP-метод, который ловит правило.")]
        private QueryMethod method;

        [SerializeField, Tooltip("Реакции по порядку попыток запроса: первая попытка получает первую, " +
                                 "после конца списка — последнюю. Не меньше одной.")]
        private MockReaction[] reactions = new MockReaction[0];

        [SerializeField, Tooltip("Процент попыток, которые вместо реакции получают транспортную ошибку, 0–100.")]
        private int failurePercent;

        /// <summary>Идентификатор правила: по нему к правилу обращается панель мока.</summary>
        public string Id => id;

        /// <summary>Действует ли правило, пока подкрутка его не тронула.</summary>
        public bool EnabledByDefault => enabledByDefault;

        /// <summary>Маска адреса: правило ловит попытки, адрес которых под неё подходит.</summary>
        public Mask Mask => mask;

        /// <summary>Режим фильтра метода: любой метод или ровно <see cref="Method"/>.</summary>
        public MockMethodFilterMode MethodFilter => methodFilter;

        /// <summary>Метод, который ловит правило в режиме «ровно заданный».</summary>
        public QueryMethod Method => method;

        /// <summary>Реакции по порядку попыток запроса.</summary>
        public IReadOnlyList<MockReaction> Reactions => reactions;

        /// <summary>Процент попыток, которые вместо реакции получают транспортную ошибку, 0…100.</summary>
        public int FailurePercent => failurePercent;
    }
}
#endif
