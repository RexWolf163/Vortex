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
    /// Ось «удар будет фатальным»: свитчер On, пока по пробе способности пешка из хранилища погибнет
    /// (<see cref="PlayerTrialController.IsKilled"/>) — выбирают её саму или другую цель, не важно. Иначе и при
    /// выключении — Off
    /// </summary>
    [RequireComponent(typeof(UIStateSwitcher))]
    public class FatalDamageView : DataStorageView<PawnShowData>
    {
        [SerializeField, AutoLink, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher stateSwitcher;

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                PlayerTrialController.OnChanged += Refresh;
        }

        protected override void DeInit()
        {
            PlayerTrialController.OnChanged -= Refresh;
            stateSwitcher.Set(SwitcherState.Off);
            base.DeInit();
        }

        protected override void OnDataUpdated() => Refresh();

        private void Refresh()
        {
            // Выключен посреди рассылки (предыдущий подписчик убрал пешку) — вызов из уже снятого списка
            if (Data != null)
                stateSwitcher.Set(PlayerTrialController.IsKilled(Data.Pawn) ? SwitcherState.On : SwitcherState.Off);
        }
    }
}
