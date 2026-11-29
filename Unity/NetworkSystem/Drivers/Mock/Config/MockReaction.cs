#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Реакция мока на одну попытку: вид; для вида «ответ» — HTTP-код, заголовки и тело (текстовый ассет
    /// или строка); задержка до исхода и длительность передачи.
    /// </summary>
    /// <remarks>
    /// Только данные. Какие поля действуют при каком виде, что брать телом — ассет или строку — и как
    /// переводить его в байты, решает драйвер; он же проверяет код. Множитель задержек — в подкрутке.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class MockReaction
    {
        [SerializeField, Tooltip("Чем мок отвечает на попытку: HTTP-ответом, транспортной ошибкой " +
                                 "или не отвечает вовсе.")]
        private MockReactionKind kind;

        [SerializeField, ShowIf(nameof(kind), MockReactionKind.Response)]
        [Tooltip("HTTP-код ответа, 100–599.")]
        private int statusCode = 200;

        [SerializeField, ShowIf(nameof(kind), MockReactionKind.Response)]
        [Tooltip("Заголовки ответа.")]
        private MockHeaderEntry[] headers = new MockHeaderEntry[0];

        [SerializeField, ShowIf(nameof(kind), MockReactionKind.Response)]
        [Tooltip("Тело ответа текстовым ассетом. Не задан — телом служит текстовое поле.")]
        private TextAsset bodyAsset;

        [SerializeField, ShowIf(nameof(kind), MockReactionKind.Response), TextArea(3, 10)]
        [Tooltip("Тело ответа текстом. Используется, если текстовый ассет не задан.")]
        private string bodyText = string.Empty;

        [SerializeField, Tooltip("Задержка до исхода, секунды: конечное число не меньше 0.")]
        private float delay = 0.1f;

        [SerializeField, Tooltip("Длительность передачи, секунды: за это время прогресс идёт от 0 до 1. " +
                                 "Конечное число не меньше 0.")]
        private float transferDuration;

        /// <summary>Вид реакции.</summary>
        public MockReactionKind Kind => kind;

        /// <summary>HTTP-код ответа.</summary>
        public int StatusCode => statusCode;

        /// <summary>Заголовки ответа.</summary>
        public IReadOnlyList<MockHeaderEntry> Headers => headers;

        /// <summary>Тело ответа текстовым ассетом. Не задан — телом служит <see cref="BodyText"/>.</summary>
        public TextAsset BodyAsset => bodyAsset;

        /// <summary>Тело ответа строкой.</summary>
        public string BodyText => bodyText;

        /// <summary>Задержка до исхода, секунды.</summary>
        public float Delay => delay;

        /// <summary>Длительность передачи, секунды: за это время прогресс идёт от 0 до 1.</summary>
        public float TransferDuration => transferDuration;

        /// <summary>Реакция со значениями по умолчанию: ответ с кодом 200.</summary>
        public MockReaction()
        {
        }

        /// <summary>Ответ с заданным кодом — для реакции по умолчанию в ассете мока.</summary>
        /// <param name="statusCode">HTTP-код ответа.</param>
        internal MockReaction(int statusCode) => this.statusCode = statusCode;
    }
}
#endif
