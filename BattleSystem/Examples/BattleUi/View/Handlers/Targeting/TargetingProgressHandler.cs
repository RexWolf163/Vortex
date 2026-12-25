using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Targeting
{
    /// <summary>
    /// Свитчер хода целеуказания (<see cref="TargetingProgress"/>): способности нужны цели
    /// (<see cref="PlayerChoiceController.Ability"/>) — <see cref="TargetingProgress.Selecting"/>, иначе —
    /// <see cref="TargetingProgress.None"/>. <see cref="TargetingProgress.Ready"/> не ставится: с последней целью
    /// способность сразу запускается. Обновление — при смене выбора, при включении — сразу
    /// </summary>
    public class TargetingProgressHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(TargetingProgress))]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            PlayerChoiceController.OnChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => PlayerChoiceController.OnChanged -= Refresh;

        private void Refresh() =>
            switcher.Set(PlayerChoiceController.Ability != null ? TargetingProgress.Selecting : TargetingProgress.None);
    }
}
