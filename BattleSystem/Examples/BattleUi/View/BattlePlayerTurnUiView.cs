using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
using Vortex.Unity.UI.TweenerSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// UI хода игрока. Сторону игрока на поле не знает — живут в разных префабах; связь через хаб UI боя.
    /// <list type="bullet">
    /// <item><see cref="uiSwitcher"/> — On, пока UI хода игрока активен (<see cref="BattleUiHub.PlayerTurnUiActive"/>:
    /// пешка ходящего игрока в Slot 1); Off на время пауз, скрытия пешки и в ход ИИ.</item>
    /// <item><see cref="readyTweener"/> — Forward, пока игрок может действовать
    /// (<see cref="PlayerChoiceController.IsInputOpen"/>), иначе — например, пока виден удар — Back. Ход передаёт сам
    /// игрок (<c>EndTurn</c>).</item>
    /// </list>
    /// </summary>
    public class BattlePlayerTurnUiView : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher uiSwitcher;

        /// <summary>
        /// Готовность к передаче хода: Forward, пока игрок может действовать, иначе Back
        /// </summary>
        [SerializeField] private TweenerHub readyTweener;

        private void OnEnable()
        {
            BattleUiHub.PlayerTurnUiActive.OnUpdate += OnTurnUiActive;
            PlayerChoiceController.IsInputOpen.OnUpdate += OnInputOpen;
            OnTurnUiActive(BattleUiHub.PlayerTurnUiActive);
            OnInputOpen(PlayerChoiceController.IsInputOpen);
        }

        private void OnDisable()
        {
            BattleUiHub.PlayerTurnUiActive.OnUpdate -= OnTurnUiActive;
            PlayerChoiceController.IsInputOpen.OnUpdate -= OnInputOpen;
            readyTweener.Back(true);
        }

        private void OnTurnUiActive(bool active) => uiSwitcher.Set(active ? SwitcherState.On : SwitcherState.Off);

        private void OnInputOpen(bool isOpen)
        {
            if (isOpen)
                readyTweener.Forward();
            else
                readyTweener.Back();
        }
    }
}
