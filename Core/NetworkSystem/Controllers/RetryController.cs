using System;
using System.Collections.Generic;
using System.Globalization;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Повторы: подходит ли итог попытки под политику, расчёт паузы, разбор заголовка <c>Retry-After</c>.
    /// </summary>
    internal static class RetryController
    {
        private const string RetryAfterName = "Retry-After";

        /// <summary>Форматы даты HTTP: основной, RFC 850 и asctime. Время — всегда GMT.</summary>
        private static readonly string[] HttpDateFormats =
        {
            "ddd, dd MMM yyyy HH':'mm':'ss 'GMT'",
            "dddd, dd-MMM-yy HH':'mm':'ss 'GMT'",
            "ddd MMM d HH':'mm':'ss yyyy"
        };

        /// <summary>Входит ли итог попытки в список повторяемых итогов политики.</summary>
        internal static bool IsRetryable(RetryPolicy policy, QueryOutcome outcome, int statusCode)
        {
            foreach (var condition in policy.Conditions)
                if (condition.Matches(outcome, statusCode))
                    return true;
            return false;
        }

        /// <summary>
        /// Пауза перед повтором, секунды: <c>min(база × множитель^(n−1), максимум)</c> со случайным разбросом;
        /// итог не больше максимальной паузы и не меньше нуля.
        /// </summary>
        /// <param name="policy">Политика повторов.</param>
        /// <param name="retryNumber">Номер повтора, с единицы.</param>
        /// <param name="random">Источник случайного разброса.</param>
        internal static float GetDelay(RetryPolicy policy, int retryNumber, Random random)
        {
            var delay = Math.Min(policy.BaseDelay * Math.Pow(policy.DelayMultiplier, retryNumber - 1),
                policy.MaxDelay);
            delay *= 1d + policy.Jitter * (2d * random.NextDouble() - 1d);
            return (float)Math.Max(0d, Math.Min(delay, policy.MaxDelay));
        }

        /// <summary>
        /// Прочитать <c>Retry-After</c>: целое число секунд или дата в одном из трёх форматов HTTP.
        /// Заголовка нет или значение не читается — <c>false</c>.
        /// </summary>
        /// <param name="headers">Заголовки ответа.</param>
        /// <param name="utcNow">Текущее время UTC — для формы с датой.</param>
        /// <param name="seconds">Пауза до повтора, секунды; не меньше нуля.</param>
        internal static bool TryGetRetryAfter(IReadOnlyDictionary<string, string> headers, DateTime utcNow,
            out float seconds)
        {
            seconds = 0f;
            if (!headers.TryGetValue(RetryAfterName, out var value))
                return false;

            value = value.Trim();
            if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var whole))
            {
                seconds = whole;
                return true;
            }

            if (!DateTime.TryParseExact(value, HttpDateFormats, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal |
                    DateTimeStyles.AllowInnerWhite, out var date))
                return false;

            seconds = (float)Math.Max(0d, (date - utcNow).TotalSeconds);
            return true;
        }
    }
}
