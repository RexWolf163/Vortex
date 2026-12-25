using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Targeting
{
    /// <summary>
    /// Свитчер режима целеуказания (<see cref="TargetingMode"/>) по тому, на какой стороне ещё ждут цель
    /// (<see cref="PlayerChoiceController.IsAwaitingTarget"/>): у противника — <see cref="TargetingMode.Enemy"/>, у своих —
    /// <see cref="TargetingMode.Ally"/>, на обеих — <see cref="TargetingMode.Any"/>, целей не указывают —
    /// <see cref="TargetingMode.None"/>. Сторона с уже выбранной целью в режим не входит. Обновление — при смене выбора,
    /// при включении — сразу.
    /// <see cref="Cancel"/> — отмена указания цели (<see cref="PlayerChoiceController.Cancel"/>), например на «Назад»
    /// </summary>
    public class TargetingModeHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(TargetingMode))]
        private UIStateSwitcher switcher;

        private void OnEnable()
        {
            PlayerChoiceController.OnChanged += Apply;
            Apply();
        }

        private void OnDisable() => PlayerChoiceController.OnChanged -= Apply;

        /// <summary>
        /// Отменить указание цели
        /// </summary>
        public void Cancel() => PlayerChoiceController.Cancel();

        private void Apply()
        {
            var ally = PlayerChoiceController.IsAwaitingTarget(BattleSides.Player);
            var enemy = PlayerChoiceController.IsAwaitingTarget(BattleSides.Enemy);
            switcher.Set(ally && enemy ? TargetingMode.Any
                : ally ? TargetingMode.Ally
                : enemy ? TargetingMode.Enemy
                : TargetingMode.None);
        }
    }
}
