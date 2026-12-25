using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Экран результата боя: свитчер <see cref="BattleResultState"/> по этапу боя.
    /// <list type="bullet">
    /// <item>Бой закончен — <see cref="BattleResultState.Win"/> или <see cref="BattleResultState.Fail"/>, но не раньше
    /// конца последнего показа (<see cref="BattleShowBus.IsShowing"/>): исход известен до анимации удара.</item>
    /// <item>Бой отказал — <see cref="BattleResultState.Fault"/>.</item>
    /// <item>Иначе — <see cref="BattleResultState.None"/>.</item>
    /// </list>
    /// Кнопки — через <c>SetActionComponent</c>: <see cref="Close"/> — закрыть бой и отпустить сценарий,
    /// <see cref="Restart"/> — начать тот же бой заново. Обе работают только в законченном бою
    /// </summary>
    public class BattleResultHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(BattleResultState))]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            BattleShowBus.IsShowing.OnUpdate += OnShowing;
            Apply();
        }

        private void OnDisable()
        {
            BattleBus.OnStateChanged -= OnStateChanged;
            BattleShowBus.IsShowing.OnUpdate -= OnShowing;
        }

        /// <summary>
        /// Закрыть законченный бой; бой ещё идёт, отказал или его нет — ничего
        /// </summary>
        public void Close()
        {
            if (BattleBus.Data.State == BattleState.EndGame)
                BattleLaunchController.Exit();
        }

        /// <summary>
        /// Начать законченный бой заново; бой ещё идёт, отказал или его нет — ничего
        /// </summary>
        public void Restart()
        {
            if (BattleBus.Data.State == BattleState.EndGame)
                BattleLaunchController.Restart();
        }

        private void OnStateChanged(BattleState previous, BattleState next) => Apply();

        private void OnShowing(bool isShowing) => Apply();

        /// <summary>Свитчер задан не везде: где-то компонент нужен только ради кнопок</summary>
        private void Apply()
        {
            if (switcher != null)
                switcher.Set(Current());
        }

        private static BattleResultState Current()
        {
            if (BattleShowBus.IsShowing)
                return BattleResultState.None;
            return BattleBus.Data.State switch
            {
                BattleState.EndGame when BattleBus.Data.Winner == BattleSides.Player => BattleResultState.Win,
                BattleState.EndGame => BattleResultState.Fail,
                BattleState.Faulted => BattleResultState.Fault,
                _ => BattleResultState.None
            };
        }
    }
}
