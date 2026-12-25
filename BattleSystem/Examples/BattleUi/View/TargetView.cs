using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Ось «выбранная цель»: свитчер On, пока пешка из хранилища выбрана целью
    /// (<see cref="PlayerChoiceController.IsSelected"/>), иначе Off. Выключение — Off
    /// </summary>
    [RequireComponent(typeof(UIStateSwitcher))]
    public class TargetView : DataStorageView<PawnShowData>
    {
        [SerializeField, AutoLink, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher stateSwitcher;

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                PlayerChoiceController.OnChanged += Refresh;
        }

        protected override void DeInit()
        {
            PlayerChoiceController.OnChanged -= Refresh;
            stateSwitcher.Set(SwitcherState.Off);
            base.DeInit();
        }

        protected override void OnDataUpdated() => Refresh();

        private void Refresh()
        {
            // Выключен посреди рассылки (предыдущий подписчик убрал пешку) — вызов из уже снятого списка
            if (Data != null)
                stateSwitcher.Set(PlayerChoiceController.IsSelected(Data.Pawn) ? SwitcherState.On : SwitcherState.Off);
        }
    }
}
