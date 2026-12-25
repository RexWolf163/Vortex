using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers.BattleLog
{
    /// <summary>
    /// Сеттеры журнала боя (<see cref="BattleLogData"/>), его пунктов и предпочтений игрока. Игровой логики не содержит
    /// </summary>
    internal static class BattleLogDataController
    {
        internal static void AddEntry(this BattleLogData log, BattleLogEntry entry)
        {
            log.EntryList.Add(entry);
            log.CallOnEntryAdded(entry);
        }

        internal static void Clear(this BattleLogData log)
        {
            log.EntryList.Clear();
            log.CallOnCleared();
        }

        /// <summary>Текст пункта; <paramref name="hidden"/> — пункт не выводится</summary>
        internal static void SetText(this BattleLogEntry entry, string text, bool hidden)
        {
            entry.Text = text;
            entry.Hidden = hidden;
            entry.CallOnUpdated();
        }

        /// <summary>Показ панели журнала — предпочтение игрока; фиксацию в хранилище делает вызывающий</summary>
        internal static void SetPanelVisible(this BattleLogPrefs prefs, bool visible) => prefs.PanelVisible = visible;
    }
}
