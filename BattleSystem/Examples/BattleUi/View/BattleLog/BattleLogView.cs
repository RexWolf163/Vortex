using Vortex.BattleSystem.Examples.BattleUi.Controllers.BattleLog;
using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;
using UnityEngine;
using Vortex.Unity.UI.PoolSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View.BattleLog
{
    /// <summary>
    /// Панель журнала боя: пункты журнала (<see cref="BattleLogData"/>), кроме скрытых, — элементами пула
    /// <see cref="pool"/> по порядку, новые в конце; ключ и данные элемента — сам пункт (текст показывает
    /// <see cref="BattleLogEntryView"/> в префабе элемента). Где новые на экране (снизу) и как гаснут старые — вёрстка.
    /// <list type="bullet">
    /// <item>Включение — пул собирается заново, очистка журнала — пул пуст.</item>
    /// <item>Смену языка пункты отрабатывают сами (их текст пересобирается).</item>
    /// </list>
    /// </summary>
    public class BattleLogView : MonoBehaviour
    {
        [SerializeField] private Pool pool;

        private static BattleLogData Log => BattleLogController.Log;

        private void OnEnable()
        {
            Log.OnEntryAdded += Show;
            Log.OnCleared += pool.Clear;
            foreach (var entry in Log.Entries)
                Show(entry);
        }

        private void OnDisable()
        {
            Log.OnEntryAdded -= Show;
            Log.OnCleared -= pool.Clear;
            pool.Clear();
        }

        private void Show(BattleLogEntry entry)
        {
            if (!entry.Hidden)
                pool.AddItem((object)entry);
        }
    }
}
