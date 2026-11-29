#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Model;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Controllers
{
    /// <summary>
    /// Выбор плана попытки мока по приоритету: офлайн → принудительная транспортная ошибка →
    /// принудительный код → первое действующее правило, совпавшее по методу и маске адреса → реакция
    /// по умолчанию. У правила берётся реакция по номеру попытки (после конца списка — последняя);
    /// случайный отказ правила подменяет её транспортной ошибкой с теми же временами.
    /// </summary>
    /// <remarks>
    /// Правило действует, если подкрутка его не выключила и оно включено в ассете или включено подкруткой.
    /// Времена реакций умножаются на множитель подкрутки; у веток без реакции (офлайн, принудительные режимы)
    /// времена нулевые. Адрес для маски собирается так же, как в ядре: схема, хост строчными, порт не
    /// по умолчанию, путь без параметров. Состояния нет: генератор случайных чисел приходит аргументом.
    /// </remarks>
    internal static class MockReactionController
    {
        private static readonly KeyValuePair<string, string>[] NoHeaders = new KeyValuePair<string, string>[0];
        private static readonly byte[] NoBody = new byte[0];

        /// <summary>Выбрать план попытки.</summary>
        /// <param name="attempt">Подготовленная попытка ядра.</param>
        /// <param name="settings">Проверенные настройки мока.</param>
        /// <param name="tweaks">Подкрутка: читается на момент вызова.</param>
        /// <param name="random">Генератор для случайных отказов.</param>
        /// <param name="isRuleMissing"><c>true</c> — до правил дошло, но ни одно не подошло.</param>
        internal static MockAttemptPlan Select(PreparedAttempt attempt, MockNetworkSettings settings, MockTweaks tweaks,
            Random random, out bool isRuleMissing)
        {
            isRuleMissing = false;
            if (tweaks.IsOffline)
                return MockAttemptPlan.TransportError(0f, 0f, "офлайн");
            if (tweaks.IsTransportErrorForced)
                return MockAttemptPlan.TransportError(0f, 0f, "принудительная транспортная ошибка");
            if (tweaks.ForcedStatus.HasValue)
                return MockAttemptPlan.Response(tweaks.ForcedStatus.Value, NoHeaders, NoBody, 0f, 0f,
                    "принудительный код");

            var multiplier = tweaks.LatencyMultiplier;
            if (TryGetMaskInput(attempt.Url, out var maskInput))
            {
                var rules = settings.Rules;
                for (var i = 0; i < rules.Count; i++)
                {
                    var rule = rules[i];
                    if (!IsRuleActive(rule, tweaks) || !IsMethodMatch(rule, attempt.Method) || !rule.Mask.IsMatch(maskInput))
                        continue;

                    var reactions = rule.Reactions;
                    var reaction = reactions[Math.Min(attempt.AttemptNumber, reactions.Count) - 1];
                    if (rule.FailurePercent > 0 && random.Next(100) < rule.FailurePercent)
                        return MockAttemptPlan.TransportError(reaction.Delay * multiplier,
                            reaction.TransferDuration * multiplier, $"случайный отказ правила «{rule.Id}»");
                    return FromReaction(reaction, multiplier, $"правило «{rule.Id}»");
                }
            }

            isRuleMissing = true;
            return FromReaction(settings.DefaultReaction, multiplier, "реакция по умолчанию");
        }

        private static bool TryGetMaskInput(string url, out string maskInput)
        {
            if (!UrlController.TryParseInput(url, out var uri))
            {
                maskInput = null;
                return false;
            }

            var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port.ToString(CultureInfo.InvariantCulture);
            maskInput = uri.Scheme + "://" + uri.Host.ToLowerInvariant() + port + uri.AbsolutePath;
            return true;
        }

        private static bool IsRuleActive(MockRule rule, MockTweaks tweaks) =>
            !tweaks.IsRuleForcedOff(rule.Id) && (rule.EnabledByDefault || tweaks.IsRuleForcedOn(rule.Id));

        private static bool IsMethodMatch(MockRule rule, QueryMethod method) =>
            rule.MethodFilter == MockMethodFilterMode.Any || rule.Method == method;

        private static MockAttemptPlan FromReaction(MockReaction reaction, float multiplier, string source)
        {
            var delay = reaction.Delay * multiplier;
            var transfer = reaction.TransferDuration * multiplier;
            return reaction.Kind switch
            {
                MockReactionKind.Response => MockAttemptPlan.Response(reaction.StatusCode, ToHeaders(reaction.Headers),
                    GetBody(reaction), delay, transfer, source),
                MockReactionKind.TransportError => MockAttemptPlan.TransportError(delay, transfer, source),
                _ => MockAttemptPlan.NoResponse(source)
            };
        }

        private static KeyValuePair<string, string>[] ToHeaders(IReadOnlyList<MockHeaderEntry> entries)
        {
            var headers = new KeyValuePair<string, string>[entries.Count];
            for (var i = 0; i < entries.Count; i++)
                headers[i] = new KeyValuePair<string, string>(entries[i].Name, entries[i].Value);
            return headers;
        }

        // Телом служит текстовый ассет, если задан (сравнение Unity: потерянная ссылка — «не задан»), иначе строка
        private static byte[] GetBody(MockReaction reaction)
        {
            if (reaction.BodyAsset != null)
                return reaction.BodyAsset.bytes;
            return string.IsNullOrEmpty(reaction.BodyText) ? NoBody : Encoding.UTF8.GetBytes(reaction.BodyText);
        }
    }
}
#endif
