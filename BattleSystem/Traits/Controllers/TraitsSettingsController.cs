using System;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.BattleSystem.Traits.Settings;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек пакета черт: ленивый поиск по типу (<see cref="SettingsAssetFinder"/>), проверенный ассет
    /// — в кэш; нет ассета, их несколько или предел шагов меньше 0 — ошибка в лог и
    /// <see cref="InvalidOperationException"/> при каждом обращении (неверный ассет не кэшируется). Кэш сбрасывается на
    /// старте сессии.
    /// </summary>
    internal static class TraitsSettingsController
    {
        private static BattleSystemTraitsSettings _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _settings = null;

        /// <summary>Настройки пакета</summary>
        /// <exception cref="InvalidOperationException">
        /// Нет ассета, их несколько или предел шагов меньше 0
        /// </exception>
        internal static BattleSystemTraitsSettings Get()
        {
            if (_settings != null)
                return _settings;

            var settings = SettingsAssetFinder.Find<BattleSystemTraitsSettings>(out var problem);
            if (settings == null)
                Fail(problem);
            if (!BattleSystemTraitsSettings.IsValidMaxLaunchSteps(settings.MaxLaunchSteps))
                Fail($"Предел шагов запуска {settings.MaxLaunchSteps} в настройках пакета черт меньше 0.");

            _settings = settings;
            return settings;
        }

        private static void Fail(string message)
        {
            TraitsTools.Error(message);
            throw new InvalidOperationException(message);
        }
    }
}
