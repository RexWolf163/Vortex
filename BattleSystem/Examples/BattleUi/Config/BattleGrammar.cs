using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Доступ к грамматическим настройкам боя (<see cref="BattleGrammarSettings"/>) с ленивым получением: ассет ищется
    /// по типу в <c>Resources</c> при первом обращении и кешируется — представления, включённые раньше инициализации
    /// систем, получают его так же. Ассета нет или их несколько — ошибка в лог (несколько — берётся первый)
    /// </summary>
    public static class BattleGrammar
    {
        private static BattleGrammarSettings _settings;

        public static BattleGrammarSettings Settings
        {
            get
            {
                if (_settings != null)
                    return _settings;

                var found = Resources.LoadAll<BattleGrammarSettings>(string.Empty);
                if (found.Length == 0)
                {
                    Debug.LogError($"[BattleGrammar] Ассет {nameof(BattleGrammarSettings)} не найден в Resources. " +
                                   "Он создаётся сам в Resources/Settings (Tools/Vortex/Debug/Check Core Assets).");
                    return null;
                }

                if (found.Length > 1)
                    Debug.LogError($"[BattleGrammar] Ассетов {nameof(BattleGrammarSettings)} в Resources: " +
                                   $"{found.Length}, нужен один. Взят «{found[0].name}».", found[0]);
                _settings = found[0];
                return _settings;
            }
        }
    }
}
