using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Settings;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Выдача проверенного ассета настроек боя: кэш или загрузка по
    /// <see cref="BattleSystemBattleSettings.ResourcePath"/> с проверкой всех полей, слота расширений и частей подсистем
    /// теми же правилами, что у самопроверки.
    /// </summary>
    /// <remarks>
    /// Исключений не бросает: нет ассета или он недопустим — ошибка в лог и null, отказ операции решает вызывающий. В
    /// кэш попадает только допустимый ассет — недопустимый проверяется заново при каждом запросе. Кэш сбрасывается на
    /// старте сессии.
    /// </remarks>
    internal static class BattleConfigController
    {
        private static BattleSystemBattleSettings _config;

        /// <summary>Проверенный ассет настроек</summary>
        /// <returns>Ассет; null — ассета нет или он недопустим (ошибки в лог)</returns>
        internal static BattleSystemBattleSettings Get()
        {
            if (_config != null)
                return _config;

            var config = Resources.Load<BattleSystemBattleSettings>(BattleSystemBattleSettings.ResourcePath);
            if (config == null)
            {
                BattleTools.Error(
                    $"Ассет настроек боя не найден по пути Resources/{BattleSystemBattleSettings.ResourcePath}.");
                return null;
            }

            if (!IsValid(config))
                return null;

            _config = config;
            return config;
        }

        /// <summary>Проверка всех полей, слота и частей подсистем; каждое нарушение — ошибка в лог</summary>
        /// <param name="config">Ассет настроек</param>
        private static bool IsValid(BattleSystemBattleSettings config)
        {
            var partProblems = new List<string>();
            config.CollectPartProblems(partProblems);
            var isValid = true;
            if (!BattleSystemBattleSettings.IsValidMaxPawnsPerSide(config.MaxPawnsPerSide))
                isValid = Fail($"максимум пешек на стороне {config.MaxPawnsPerSide} меньше 1");
            if (!BattleSystemBattleSettings.IsValidHpShare(config.HpShare))
                isValid = Fail($"доля HP {config.HpShare} вне (0; 1]");
            if (!BattleSystemBattleSettings.IsValidManaShare(config.ManaShare))
                isValid = Fail($"доля маны {config.ManaShare} вне [0; 1]");
            if (!BattleSystemBattleSettings.IsValidWatchdogSeconds(config.WatchdogSeconds))
                isValid = Fail($"время сторожа {config.WatchdogSeconds} с не больше 0 или не конечно");
            if (!config.HasRollLogic)
                isValid = Fail("логика броска не выбрана или её тип не найден");
            if (!config.HasValidExtensions())
                isValid = Fail("в слоте расширений пустой элемент, потерянный тип или повтор типа");
            if (!config.HasValidPawnExtensions())
                isValid = Fail("в списке расширений пешки пустой элемент, потерянный тип или повтор типа");
            if (!config.HasValidBattleExtensions())
                isValid = Fail("в списке расширений боя пустой элемент, потерянный тип или повтор типа");
            foreach (var problem in partProblems)
                isValid = Fail(problem);
            return isValid;
        }

        private static bool Fail(string problem)
        {
            BattleTools.Error($"Настройки боя недопустимы: {problem}.");
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _config = null;
    }
}
