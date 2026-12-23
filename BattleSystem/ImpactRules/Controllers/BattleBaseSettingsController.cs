using System;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек основы: ленивая загрузка по
    /// <see cref="BattleSystemImpactRulesSettings.ResourcePath"/> в кэш внутреннего состояния. Вызывается вне кадра —
    /// при постановке корня.
    /// </summary>
    internal static class BattleBaseSettingsController
    {
        /// <summary>Загруженные настройки</summary>
        /// <exception cref="InvalidOperationException">Ассета нет или предел цепочки недопустим</exception>
        internal static BattleSystemImpactRulesSettings Get()
        {
            if (BaseState.Settings != null)
                return BaseState.Settings;

            var path = BattleSystemImpactRulesSettings.ResourcePath;
            var settings = Resources.Load<BattleSystemImpactRulesSettings>(path);
            if (settings == null)
                Fail($"Ассет настроек основы не найден по пути Resources/{path}.");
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
