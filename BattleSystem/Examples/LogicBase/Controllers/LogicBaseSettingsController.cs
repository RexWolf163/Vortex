using System;
using Vortex.BattleSystem.Examples.LogicBase.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.Examples.LogicBase.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек Logic base: поиск по типу один раз за сессию (<see cref="SettingsAssetFinder"/>); нет
    /// ассета или их несколько — ошибка в лог и <see cref="InvalidOperationException"/> при каждом обращении. Отказ не
    /// зависит от флага строгости.
    /// </summary>
    internal static class LogicBaseSettingsController
    {
        /// <summary>Настройки пакета</summary>
        /// <exception cref="InvalidOperationException">Нет ассета настроек или их несколько</exception>
        internal static BattleSystemLogicBaseSettings Get()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemLogicBaseSettings>(out var problem);
            if (settings != null)
                return settings;

            LogicBaseTools.Error(problem);
            throw new InvalidOperationException(problem);
        }
    }
}
