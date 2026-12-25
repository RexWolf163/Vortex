using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;
using UnityEngine;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.BattleLog
{
    /// <summary>
    /// Текст пункта журнала боя из хранилища в <see cref="UIComponent"/>. Текст уже переведён и окрашен — локализацию
    /// на компоненте включать не нужно. Обновление — при смене пункта и по его <c>OnUpdateData</c> (смена языка);
    /// пункта нет — пустая строка
    /// </summary>
    public class BattleLogEntryView : DataStorageView<BattleLogEntry>
    {
        [SerializeField] private UIComponent text;

        protected override void Init()
        {
            base.Init();
            if (Data == null && text != null)
                text.SetText(string.Empty);
        }

        protected override void OnDataUpdated()
        {
            if (text != null)
                text.SetText(Data.Text ?? string.Empty);
        }
    }
}
