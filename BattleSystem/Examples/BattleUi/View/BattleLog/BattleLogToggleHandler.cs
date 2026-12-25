using Vortex.BattleSystem.Examples.BattleUi.Controllers.BattleLog;
using Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.BattleLog
{
    /// <summary>
    /// Показ панели журнала боя по кнопке: свитчер <see cref="switcher"/> — <c>On</c> (панель показана) / <c>Off</c>.
    /// Состояние — предпочтение игрока (<see cref="BattleLogPrefs.PanelVisible"/> в глобальном хранилище): общее для всех
    /// сохранений, переживает перезапуск. <see cref="Toggle"/> — переключить и зафиксировать; при включении — состояние
    /// из хранилища (до его загрузки — значение по умолчанию: показана)
    /// </summary>
    public class BattleLogToggleHandler : MonoBehaviour
    {
        [SerializeField] private UIStateSwitcher switcher;

        private void OnEnable() => Apply();

        public void Toggle()
        {
            var prefs = GlobalSaveController.Get<BattleLogPrefs>();
            if (prefs == null)
                return;
            prefs.SetPanelVisible(!prefs.PanelVisible);
            GlobalSaveController.Commit<BattleLogPrefs>();
            Apply();
        }

        private void Apply()
        {
            var prefs = GlobalSaveController.Get<BattleLogPrefs>();
            if (switcher != null && prefs != null)
                switcher.Set(prefs.PanelVisible ? SwitcherState.On : SwitcherState.Off);
        }
    }
}
