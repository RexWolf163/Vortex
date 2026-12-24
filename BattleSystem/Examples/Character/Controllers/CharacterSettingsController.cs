using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Settings;

namespace Vortex.BattleSystem.Examples.Character.Controllers
{
    /// <summary>
    /// Доступ к ассету настроек пакета в игре: ленивая загрузка по
    /// <see cref="BattleSystemCharacterSettings.ResourcePath"/> в кэш; нет ассета или формулы роста — ошибка в лог и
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
        /// <exception cref="InvalidOperationException">Нет ассета или формулы роста</exception>
        internal static BattleSystemCharacterSettings Get()
        {
            if (_settings != null)
                return _settings;

            var settings = Resources.Load<BattleSystemCharacterSettings>(BattleSystemCharacterSettings.ResourcePath);
            if (settings == null)
                Fail("Ассет настроек пакета персонажей не найден по пути " +
                     $"Resources/{BattleSystemCharacterSettings.ResourcePath}.");
            if (!settings.HasGrowthFormula)
                Fail("В настройках пакета персонажей нет формулы роста: слот пуст или тип формулы не найден.");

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
