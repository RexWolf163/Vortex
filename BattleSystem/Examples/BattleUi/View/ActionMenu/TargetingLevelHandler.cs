using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Мост указания целей (<see cref="PlayerChoiceController.Ability"/>) в уровень меню действий.
    /// <list type="bullet">
    /// <item>Способности понадобились цели — переход на уровень <see cref="targetingLevel"/>
    /// (<see cref="ActionMenuNavigator.Open"/>): уровень, где её выбрали, уходит в историю.</item>
    /// <item>Цели больше не указывают (способность запущена, отмена, конец хода) — возврат на прошлый уровень
    /// (<see cref="ActionMenuNavigator.Back"/>), если меню всё ещё на уровне целеуказания.</item>
    /// <item>Замена способности посреди указания — уровень не меняется.</item>
    /// <item>При включении — сразу по текущему выбору.</item>
    /// </list>
    /// Выбор решает контроллер, мост лишь переключает уровень: навигация игрока и указание целей остаются разными осями
    /// </summary>
    public class TargetingLevelHandler : MonoBehaviour
    {
        [SerializeField] private ActionMenuNavigator navigator;

        /// <summary>
        /// Уровень целеуказания (имя состояния свитчера уровней)
        /// </summary>
        [SerializeField] private string targetingLevel = "Targeting";

        private void OnEnable()
        {
            PlayerChoiceController.OnChanged += Apply;
            Apply();
        }

        private void OnDisable() => PlayerChoiceController.OnChanged -= Apply;

        private void Apply()
        {
            if (navigator == null)
                return;
            var isTargeting = PlayerChoiceController.Ability != null;
            var onLevel = navigator.CurrentLevel == targetingLevel;
            if (isTargeting && !onLevel)
                navigator.Open(targetingLevel);
            else if (!isTargeting && onLevel)
                navigator.Back();
        }
    }
}
