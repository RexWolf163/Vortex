using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Settings;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Доступ к настройкам «Математика боя», проверенным перед первым расчётом сессии. Правила допустимости — у самого
    /// элемента и у выбранных правил, здесь их только опрашивают.
    /// </summary>
    /// <remarks>
    /// Помнит только ссылку на проверенный элемент: другой экземпляр проверяется заново, недопустимый не запоминается —
    /// отказывает каждый следующий расчёт. Ссылка сбрасывается на старте сессии.
    /// </remarks>
    internal static class CombatMathSettingsController
    {
        private static CombatMathSettings _verified;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _verified = null;

        /// <summary>Проверенные настройки</summary>
        /// <param name="operation">Имя операции — для текста отказа</param>
        /// <exception cref="InvalidOperationException">Элемента нет или он нарушает правила допустимости</exception>
        internal static CombatMathSettings Get(string operation)
        {
            var settings = BattleBus.GetExtension<CombatMathSettings>();
            if (settings == null)
                throw new InvalidOperationException(
                    $"{operation}: настройки «Математика боя» недоступны: в ассете настроек боя нет элемента " +
                    $"{nameof(CombatMathSettings)} или ассета нет, или он недопустим целиком — тогда ошибки уже в логе. " +
                    $"Ассет: Resources/{BattleSystemBattleSettings.ResourcePath}.");

            if (ReferenceEquals(settings, _verified))
                return settings;

            var violations = new List<string>();
            foreach (var (field, message) in settings.Violations())
                violations.Add($"{field}: {message}");
            AddRule(violations, nameof(settings.DamageFormula), settings.DamageFormula, operation);
            AddRule(violations, nameof(settings.DodgeChanceFormula), settings.DodgeChanceFormula, operation);
            AddRule(violations, nameof(settings.CritChanceFormula), settings.CritChanceFormula, operation);
            AddRule(violations, nameof(settings.ChanceCheck), settings.ChanceCheck, operation);
            if (violations.Count > 0)
                throw new InvalidOperationException(
                    $"{operation}: настройки «Математика боя» недопустимы:\n{string.Join("\n", violations)}");

            _verified = settings;
            return settings;
        }

        /// <summary>Дописать нарушения параметров правила; о пустом слоте уже сказал сам элемент</summary>
        private static void AddRule(List<string> violations, string slot, CombatRule rule, string operation)
        {
            if (rule == null)
                return;
            try
            {
                using (RuleCallController.Enter(rule))
                    foreach (var (field, message) in rule.Violations())
                        violations.Add($"{slot}.{field}: {message}");
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"{operation}: настройки «Математика боя», слот {slot}: проверка правила {rule.GetType().Name} " +
                    $"отказала: {exception.Message}", exception);
            }
        }
    }
}
