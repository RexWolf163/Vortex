using System;
using UnityEngine;
using Vortex.BattleSystem.Traits.Settings;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек пакета черт: ленивая загрузка по <see cref="BattleSystemTraitsSettings.ResourcePath"/> в
    /// кэш; нет ассета или предел шагов меньше 0 — ошибка в лог и <see cref="InvalidOperationException"/> при каждом
    /// обращении (неверный ассет не кэшируется). Кэш сбрасывается на старте сессии.
    /// </summary>
    internal static class TraitsSettingsController
    {
        private static BattleSystemTraitsSettings _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _settings = null;

        /// <summary>Настройки пакета</summary>
        /// <exception cref="InvalidOperationException">Нет ассета или предел шагов меньше 0</exception>
        internal static BattleSystemTraitsSettings Get()
        {
            if (_settings != null)
                return _settings;

            var settings = Resources.Load<BattleSystemTraitsSettings>(BattleSystemTraitsSettings.ResourcePath);
            if (settings == null)
                Fail("Ассет настроек пакета черт не найден по пути " +
                     $"Resources/{BattleSystemTraitsSettings.ResourcePath}.");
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
