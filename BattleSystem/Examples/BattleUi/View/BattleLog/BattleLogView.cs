using System;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.BattleUi.Controllers.BattleLog;
using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.DatabaseSystem.Attributes;
using Vortex.Unity.UI.PoolSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View.BattleLog
{
    /// <summary>
    /// Панель журнала боя: пункты журнала (<see cref="BattleLogData"/>) — элементами пула <see cref="pool"/> по порядку,
    /// новые в конце; ключ и данные элемента — сам пункт (текст показывает <see cref="BattleLogEntryView"/> в префабе
    /// элемента). Где новые на экране (снизу) и как гаснут старые — вёрстка.
    /// <list type="bullet">
    /// <item>Не показываются: скрытые пункты, виды событий из <see cref="blackList"/> и всё о баффах из
    /// <see cref="buffBlackList"/>.</item>
    /// <item>Включение — пул собирается заново, очистка журнала — пул пуст.</item>
    /// <item>Смену языка пункты отрабатывают сами (их текст пересобирается).</item>
    /// </list>
    /// </summary>
    public class BattleLogView : MonoBehaviour
    {
        [SerializeField] private Pool pool;

        [InfoBox("Виды событий, которые эта панель не показывает. В самом журнале они остаются. Пусто — показывается всё.")]
        [SerializeField]
        private BattleLogEntryType[] blackList = new BattleLogEntryType[0];

        [InfoBox("Баффы, о которых эта панель не пишет ничего: ни наложение, ни конец, ни урон. Сюда — служебные баффы. " +
                 "Пусто — показываются все.")]
        [SerializeField, DbRecord(typeof(BuffDefinition))]
        private string[] buffBlackList = new string[0];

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
            if (!entry.Hidden && !IsBlackListed(entry))
                pool.AddItem((object)entry);
        }

        private bool IsBlackListed(BattleLogEntry entry) => Array.IndexOf(blackList, entry.Type) >= 0
            || entry.BuffId != null && Array.IndexOf(buffBlackList, entry.BuffId) >= 0;
    }
}
