using System;
using System.Collections.Generic;

namespace Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog
{
    /// <summary>
    /// Журнал текущего боя: пункты в порядке показа событий. Один экземпляр на всё время работы; очищается, когда бой
    /// выключен и когда загружается новый. В сохранение не попадает. Изменение — через
    /// <see cref="Controllers.BattleLog.BattleLogDataController"/>
    /// </summary>
    public class BattleLogData
    {
        /// <summary>Пункт добавлен в конец</summary>
        public event Action<BattleLogEntry> OnEntryAdded;

        /// <summary>Журнал очищен</summary>
        public event Action OnCleared;

        internal readonly List<BattleLogEntry> EntryList = new();

        /// <summary>Пункты по порядку</summary>
        public IReadOnlyList<BattleLogEntry> Entries => EntryList;

        internal void CallOnEntryAdded(BattleLogEntry entry) => OnEntryAdded?.Invoke(entry);

        internal void CallOnCleared() => OnCleared?.Invoke();
    }
}
