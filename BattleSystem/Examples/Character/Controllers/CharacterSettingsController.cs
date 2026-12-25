using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.Examples.Character.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек пакета в игре: ленивый поиск по типу (<see cref="SettingsAssetFinder"/>), проверенный
    /// ассет — в кэш; нет ассета, их несколько, нет формулы роста или негоден коэффициент здоровья — ошибка в лог и
    /// <see cref="InvalidOperationException"/> при каждом обращении (неверный ассет не кэшируется). Кэш сбрасывается на
    /// старте сессии.
    /// </summary>
    /// <remarks>
    /// Только для игры: редактор читает ассет сам, иначе каждая перерисовка инспектора писала бы ошибку в лог.
    /// </remarks>
    internal static class CharacterSettingsController
    {
        private static BattleSystemCharacterSettings _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _settings = null;

        /// <summary>Настройки пакета</summary>
        /// <exception cref="InvalidOperationException">
        /// Нет ассета, их несколько, нет формулы роста или коэффициент здоровья меньше 1
        /// </exception>
        internal static BattleSystemCharacterSettings Get()
        {
            if (_settings != null)
                return _settings;

            var settings = SettingsAssetFinder.Find<BattleSystemCharacterSettings>(out var problem);
            if (settings == null)
                Fail(problem);
            if (!settings.HasGrowthFormula)
                Fail("В настройках пакета персонажей нет формулы роста: слот пуст или тип формулы не найден.");
            if (!settings.HasValidHealthCoefficient)
                Fail($"В настройках пакета персонажей коэффициент здоровья {settings.HealthCoefficient} меньше " +
                     $"{BattleSystemCharacterSettings.MinHealthCoefficient}.");

            _settings = settings;
            return settings;
        }

        private static void Fail(string message)
        {
            CharacterTools.Error(message);
            throw new InvalidOperationException(message);
        }
    }
}
