using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.LogicBase.Settings;

namespace Vortex.BattleSystem.Examples.LogicBase.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек Logic base: ленивая загрузка по
    /// <see cref="BattleSystemLogicBaseSettings.ResourcePath"/> в кэш; нет ассета — ошибка в лог и
    /// <see cref="InvalidOperationException"/> при каждом обращении (отсутствие не кэшируется). Отказ не зависит от
    /// флага строгости. Кэш сбрасывается на старте сессии.
    /// </summary>
    internal static class LogicBaseSettingsController
    {
        private static BattleSystemLogicBaseSettings _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _settings = null;

        /// <summary>Настройки пакета</summary>
        /// <exception cref="InvalidOperationException">Нет ассета настроек</exception>
        internal static BattleSystemLogicBaseSettings Get()
        {
            if (_settings != null)
                return _settings;

            var settings = Resources.Load<BattleSystemLogicBaseSettings>(BattleSystemLogicBaseSettings.ResourcePath);
            if (settings == null)
                Fail("Ассет настроек Logic base не найден по пути " +
                     $"Resources/{BattleSystemLogicBaseSettings.ResourcePath}.");

            _settings = settings;
            return settings;
        }

        private static void Fail(string message)
        {
            LogicBaseTools.Error(message);
            throw new InvalidOperationException(message);
        }
    }
}
