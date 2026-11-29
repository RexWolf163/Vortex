#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Model
{
    /// <summary>
    /// То, чем мок ответит на одну попытку, решённое при её создании: вид исхода; для ответа — HTTP-код,
    /// заголовки и байты тела; задержка до исхода и длительность передачи — уже с множителем подкрутки;
    /// подпись источника поведения для лога.
    /// </summary>
    /// <remarks>
    /// Неизменяемый: создаётся только фабриками, конструктор проверяет свои значения (fast-fail).
    /// Бесконечные задержка и длительность допустимы — исход не наступит, попытку прервёт таймаут ядра.
    /// Отсчёт времени, проверка файлов тела и лимита ответа — дело попытки.
    /// </remarks>
    internal sealed class MockAttemptPlan
    {
        private const string LogTag = nameof(MockAttemptPlan);

        /// <summary>Вид исхода.</summary>
        internal MockReactionKind Kind { get; }

        /// <summary>HTTP-код ответа. У других видов — 0.</summary>
        internal int StatusCode { get; }

        /// <summary>Заголовки ответа. У других видов — пусто.</summary>
        internal IReadOnlyList<KeyValuePair<string, string>> Headers { get; }

        /// <summary>Байты тела ответа. Не изменять. У других видов — пусто.</summary>
        internal byte[] Body { get; }

        /// <summary>Задержка до исхода, секунды.</summary>
        internal float Delay { get; }

        /// <summary>Длительность передачи, секунды: за это время прогресс идёт от 0 до 1.</summary>
        internal float TransferDuration { get; }

        /// <summary>Откуда взято поведение: правило, ветка подкрутки, реакция по умолчанию.</summary>
        internal string Source { get; }

        private MockAttemptPlan(MockReactionKind kind, int statusCode, IReadOnlyList<KeyValuePair<string, string>> headers,
            byte[] body, float delay, float transferDuration, string source)
        {
            if (!(delay >= 0f))
                throw Fail($"задержка {delay.ToString(CultureInfo.InvariantCulture)} недопустима — нужно не меньше 0.");
            if (!(transferDuration >= 0f))
                throw Fail($"длительность {transferDuration.ToString(CultureInfo.InvariantCulture)} недопустима — " +
                           "нужно не меньше 0.");
            if (kind == MockReactionKind.Response && statusCode <= 0)
                throw Fail($"ответ без HTTP-кода ({statusCode}).");

            Kind = kind;
            StatusCode = statusCode;
            Headers = headers;
            Body = body;
            Delay = delay;
            TransferDuration = transferDuration;
            Source = source;
        }

        /// <summary>HTTP-ответ.</summary>
        internal static MockAttemptPlan Response(int statusCode, IReadOnlyList<KeyValuePair<string, string>> headers,
            byte[] body, float delay, float transferDuration, string source) =>
            new(MockReactionKind.Response, statusCode, headers, body, delay, transferDuration, source);

        /// <summary>Транспортная ошибка после задержки и передачи.</summary>
        internal static MockAttemptPlan TransportError(float delay, float transferDuration, string source) =>
            new(MockReactionKind.TransportError, 0, Array.Empty<KeyValuePair<string, string>>(), Array.Empty<byte>(),
                delay, transferDuration, source);

        /// <summary>Нет ответа: попытка не завершается, её прерывает таймаут ядра.</summary>
        internal static MockAttemptPlan NoResponse(string source) =>
            new(MockReactionKind.NoResponse, 0, Array.Empty<KeyValuePair<string, string>>(), Array.Empty<byte>(),
                0f, 0f, source);

        private static Exception Fail(string message)
        {
            var text = $"[{LogTag}] План попытки мока: {message}";
            Debug.LogError(text);
            return new ArgumentOutOfRangeException(null, text);
        }
    }
}
#endif
