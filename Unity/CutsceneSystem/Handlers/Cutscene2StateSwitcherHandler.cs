using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Unity.CutsceneSystem.Bus;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Unity.CutsceneSystem.Handlers
{
    /// <summary>
    /// Гонит <see cref="UIStateSwitcher"/> по признаку «катсцена открыта»: <see cref="SwitcherState.On"/>, пока
    /// катсцена открывается (грузится) или идёт, <see cref="SwitcherState.Off"/> — без неё.
    ///
    /// Источник — <see cref="CutsceneBus.IsActive"/>, тот же, что у условия интерфейса <c>NoneCutscene</c>.
    /// Перепроверка — на включении, по началу открытия (<see cref="CutsceneBus.OnShowOpening"/>) и концу показа
    /// (<see cref="CutsceneBus.OnShowFinished"/>): свитчер переключается в кадре, когда оркестратор принял
    /// открытие, и после выгрузки контента
    /// </summary>
    public class Cutscene2StateSwitcherHandler : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher switcher;

        private bool _subscribed;

        private void OnEnable()
        {
            if (switcher == null)
            {
                Debug.LogError($"[Cutscene2StateSwitcherHandler] No UIStateSwitcher selected for {name}", this);
                return;
            }

            CutsceneBus.OnShowOpening += OnShowEvent;
            CutsceneBus.OnShowFinished += OnShowEvent;
            _subscribed = true;
            Apply();
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            CutsceneBus.OnShowOpening -= OnShowEvent;
            CutsceneBus.OnShowFinished -= OnShowEvent;
            _subscribed = false;
        }

        private void OnShowEvent(string key) => Apply();

        private void Apply() => switcher.Set(CutsceneBus.IsActive ? SwitcherState.On : SwitcherState.Off);
    }
}
