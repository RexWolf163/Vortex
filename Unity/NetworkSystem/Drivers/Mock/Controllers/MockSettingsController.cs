#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Controllers
{
    /// <summary>
    /// Проверка настроек мока при инициализации: реакция по умолчанию и правила — идентификатор непустой
    /// и уникальный, маска задана и валидна, реакций не меньше одной, процент отказов 0…100; у каждой
    /// реакции задержка и длительность — конечные и не меньше 0; у реакции вида «ответ» — HTTP-код
    /// в допустимых границах и непустые имена заголовков.
    /// </summary>
    /// <remarks>
    /// Первая ошибка — fast-fail: сообщение называет ассет, правило, реакцию, поле, значение и диапазон.
    /// Код у реакций других видов не проверяется (поле скрыто и не действует); метод правила при фильтре
    /// «любой» — тоже. Общие настройки связи проверяет ядро.
    /// </remarks>
    internal static class MockSettingsController
    {
        private const string LogTag = nameof(MockSettingsController);

        /// <summary>Проверить настройки мока. Ошибка — исключение с сообщением в логе.</summary>
        internal static void Validate(MockNetworkSettings settings)
        {
            ValidateReaction(settings, settings.DefaultReaction, "реакция по умолчанию");

            var numbersById = new Dictionary<string, int>(StringComparer.Ordinal);
            var rules = settings.Rules;
            for (var i = 0; i < rules.Count; i++)
                ValidateRule(settings, rules[i], i + 1, numbersById);
        }

        private static void ValidateRule(MockNetworkSettings settings, MockRule rule, int number,
            Dictionary<string, int> numbersById)
        {
            if (string.IsNullOrEmpty(rule.Id))
                throw Fail(settings, $"правило №{number}: идентификатор не задан.");
            if (numbersById.TryGetValue(rule.Id, out var first))
                throw Fail(settings, $"правила №{first} и №{number}: идентификатор «{rule.Id}» повторяется.");
            numbersById.Add(rule.Id, number);

            var owner = $"правило №{number} «{rule.Id}»";
            if (rule.Mask == null)
                throw Fail(settings, $"{owner}: маска адреса не задана.");
            var validation = rule.Mask.Validate();
            if (!validation.IsValid)
                throw Fail(settings, $"{owner}: маска адреса невалидна — {validation.Message}");

            var reactions = rule.Reactions;
            if (reactions.Count == 0)
                throw Fail(settings, $"{owner}: нет ни одной реакции.");
            if (rule.FailurePercent < 0 || rule.FailurePercent > 100)
                throw Fail(settings, $"{owner}: процент случайных отказов {rule.FailurePercent} вне диапазона 0…100.");

            for (var j = 0; j < reactions.Count; j++)
                ValidateReaction(settings, reactions[j], $"{owner}, реакция №{j + 1}");
        }

        private static void ValidateReaction(MockNetworkSettings settings, MockReaction reaction, string owner)
        {
            if (!IsTime(reaction.Delay))
                throw Fail(settings, $"{owner}: задержка {Format(reaction.Delay)} недопустима — нужно конечное " +
                                     "число не меньше 0.");
            if (!IsTime(reaction.TransferDuration))
                throw Fail(settings, $"{owner}: длительность передачи {Format(reaction.TransferDuration)} " +
                                     "недопустима — нужно конечное число не меньше 0.");

            if (reaction.Kind != MockReactionKind.Response)
                return;

            if (reaction.StatusCode < MockTweaksController.MinStatusCode
                || reaction.StatusCode > MockTweaksController.MaxStatusCode)
                throw Fail(settings, $"{owner}: HTTP-код {reaction.StatusCode} вне диапазона " +
                                     $"{MockTweaksController.MinStatusCode}…{MockTweaksController.MaxStatusCode}.");

            var headers = reaction.Headers;
            for (var k = 0; k < headers.Count; k++)
                if (string.IsNullOrEmpty(headers[k].Name))
                    throw Fail(settings, $"{owner}: заголовок №{k + 1} без имени.");
        }

        private static bool IsTime(float value) => value >= 0f && !float.IsInfinity(value);

        private static string Format(float value) => value.ToString(CultureInfo.InvariantCulture);

        private static Exception Fail(MockNetworkSettings settings, string message)
        {
            var text = $"[{LogTag}] Настройки мока «{settings.name}»: {message}";
            Debug.LogError(text, settings);
            return new InvalidOperationException(text);
        }
    }
}
#endif
