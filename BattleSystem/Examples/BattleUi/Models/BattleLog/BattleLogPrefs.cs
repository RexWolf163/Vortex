using Vortex.Core.SaveSystem.Abstraction;

namespace Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog
{
    /// <summary>
    /// Предпочтения игрока по журналу боя — модуль глобального хранилища: общий для всех сохранений, переживает
    /// перезапуск. Пишет <c>View.BattleLog.BattleLogToggleHandler</c>.
    /// У класса обязан оставаться публичный конструктор без параметров — хранилище собирает модули рефлексией
    /// </summary>
    public class BattleLogPrefs : IGlobalData
    {
        /// <summary>Панель журнала показана</summary>
        public bool PanelVisible { get; internal set; } = true;

        public string GetGlobalKey() => "jRPG.BattleLogPrefs";
    }
}
