#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Model;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Controllers
{
    /// <summary>
    /// Операции записи в подкрутку мока, по одной на каждое изменение, доступное с панели: офлайн, множитель
    /// задержек, принудительные код и транспортная ошибка, включение и выключение правила, сброс. Здесь же —
    /// границы HTTP-кода, допустимого в моке.
    /// </summary>
    /// <remarks>
    /// Состояния нет: подкрутку передаёт вызывающий. Операция сама проверяет свой аргумент; недопустимое
    /// значение — предупреждение в лог, подкрутка не меняется. Как записанные значения влияют на ответ мока
    /// и действует ли правило с учётом ассета — решает драйвер. Запись в подкрутку в обход этих операций
    /// обходит и проверки.
    /// </remarks>
    internal static class MockTweaksController
    {
        /// <summary>Наименьший HTTP-код, допустимый в моке.</summary>
        internal const int MinStatusCode = 100;

        /// <summary>Наибольший HTTP-код, допустимый в моке.</summary>
        internal const int MaxStatusCode = 599;

        private const string LogTag = nameof(MockTweaksController);

        /// <summary>Включить или выключить офлайн.</summary>
        internal static void SetOffline(this MockTweaks tweaks, bool isOffline) => tweaks.IsOffline = isOffline;

        /// <summary>Переключить офлайн на противоположное значение.</summary>
        internal static void ToggleOffline(this MockTweaks tweaks) => tweaks.IsOffline = !tweaks.IsOffline;

        /// <summary>
        /// Задать множитель задержек и длительностей реакций. Допустимо конечное число не меньше 0
        /// (0 — мгновенные ответы); иначе — предупреждение, множитель остаётся прежним.
        /// </summary>
        internal static void SetLatencyMultiplier(this MockTweaks tweaks, float multiplier)
        {
            if (!(multiplier >= 0f) || float.IsInfinity(multiplier))
            {
                Warn($"Множитель задержек {multiplier.ToString(CultureInfo.InvariantCulture)} недопустим: " +
                     "нужно конечное число не меньше 0 — множитель не изменён.");
                return;
            }

            tweaks.LatencyMultiplier = multiplier;
        }

        /// <summary>
        /// Задать принудительный HTTP-код. Код вне допустимых границ — предупреждение, прежнее значение
        /// остаётся. Принудительную транспортную ошибку не снимает: пока она включена, код не действует.
        /// </summary>
        internal static void ForceStatus(this MockTweaks tweaks, int code)
        {
            if (code < MinStatusCode || code > MaxStatusCode)
            {
                Warn($"HTTP-код {code} вне диапазона {MinStatusCode}…{MaxStatusCode} — " +
                     "принудительный код не изменён.");
                return;
            }

            tweaks.ForcedStatus = code;
        }

        /// <summary>Включить принудительную транспортную ошибку. Принудительный код не снимает.</summary>
        internal static void ForceTransportError(this MockTweaks tweaks) => tweaks.IsTransportErrorForced = true;

        /// <summary>
        /// Снять принудительные код и транспортную ошибку. Офлайн, множитель и правила не трогает.
        /// </summary>
        internal static void ClearForced(this MockTweaks tweaks)
        {
            tweaks.ForcedStatus = null;
            tweaks.IsTransportErrorForced = false;
        }

        /// <summary>
        /// Включить правило поверх ассета: из выключенных оно убирается. Идентификатора нет среди правил —
        /// предупреждение, подкрутка не меняется.
        /// </summary>
        /// <param name="tweaks">Подкрутка.</param>
        /// <param name="rules">Правила ассета: по ним проверяется идентификатор.</param>
        /// <param name="id">Идентификатор правила.</param>
        internal static void EnableRule(this MockTweaks tweaks, IReadOnlyList<MockRule> rules, string id)
        {
            if (!IsKnownRule(rules, id))
                return;

            tweaks.RemoveForcedOffRule(id);
            tweaks.AddForcedOnRule(id);
        }

        /// <summary>
        /// Выключить правило: из включённых поверх ассета оно убирается. Идентификатора нет среди правил —
        /// предупреждение, подкрутка не меняется.
        /// </summary>
        /// <param name="tweaks">Подкрутка.</param>
        /// <param name="rules">Правила ассета: по ним проверяется идентификатор.</param>
        /// <param name="id">Идентификатор правила.</param>
        internal static void DisableRule(this MockTweaks tweaks, IReadOnlyList<MockRule> rules, string id)
        {
            if (!IsKnownRule(rules, id))
                return;

            tweaks.RemoveForcedOnRule(id);
            tweaks.AddForcedOffRule(id);
        }

        /// <summary>Вернуть подкрутку к начальному состоянию: отклонений от ассета нет.</summary>
        internal static void ResetAll(this MockTweaks tweaks) => tweaks.Reset();

        /// <summary>
        /// Есть ли правило с таким идентификатором. Нет или идентификатор не задан — пишет предупреждение.
        /// </summary>
        private static bool IsKnownRule(IReadOnlyList<MockRule> rules, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                Warn("Идентификатор правила не задан — подкрутка не изменена.");
                return false;
            }

            for (var i = 0; i < rules.Count; i++)
                if (string.Equals(rules[i].Id, id, StringComparison.Ordinal))
                    return true;

            Warn($"Правило «{id}» не найдено в настройках мока — подкрутка не изменена.");
            return false;
        }

        private static void Warn(string message) => Debug.LogWarning($"[{LogTag}] {message}");
    }
}
#endif
