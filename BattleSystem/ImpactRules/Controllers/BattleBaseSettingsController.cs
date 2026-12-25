using System;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек основы: ленивый поиск по типу (<see cref="SettingsAssetFinder"/>), проверенный ассет — в
    /// кэш внутреннего состояния. Вызывается вне кадра — при постановке корня.
    /// </summary>
    internal static class BattleBaseSettingsController
    {
        /// <summary>Загруженные настройки</summary>
        /// <exception cref="InvalidOperationException">
        /// Ассета нет, их несколько или предел цепочки недопустим
        /// </exception>
        internal static BattleSystemImpactRulesSettings Get()
        {
            if (BaseState.Settings != null)
                return BaseState.Settings;

            var settings = SettingsAssetFinder.Find<BattleSystemImpactRulesSettings>(out var problem);
            if (settings == null)
                Fail(problem);
            if (!BattleSystemImpactRulesSettings.IsValidMaxChainLength(settings.MaxChainLength))
                Fail($"Предел длины цепочки {settings.MaxChainLength} в настройках основы меньше 1.");

            BaseState.Settings = settings;
            return settings;
        }

        private static void Fail(string message)
        {
            BattleBaseTools.Error(message);
            throw new InvalidOperationException(message);
        }
    }
}
