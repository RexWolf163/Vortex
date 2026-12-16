using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.Sdk.Core.Conditions
{
    /// <summary>
    /// Условие «с момента подписки прошло <see cref="seconds"/> игровых секунд» (<see cref="GameTimer"/>: на паузе
    /// игры отсчёт заморожен). Каждый <see cref="InitListeners"/> начинает отсчёт заново.
    /// </summary>
    /// <remarks>
    /// Никого не будит: признак ставится по истечении, перепроверку делает владелец условия. Осмысленно только
    /// в группах с подпиской (<c>InitListeners</c>); в разовой группе подписки нет — <see cref="Check"/> всегда
    /// <c>false</c>.
    /// </remarks>
    [Serializable]
    public sealed class GameTimeCondition : UnityConditionLogic
    {
        [SerializeField, Min(0)]
        [InfoBox("Истинно, если с момента подписки (InitListeners) прошло столько игровых секунд; пауза игры " +
                 "отсчёт замораживает. Никого не будит; в разовой группе без подписки всегда ложно.")]
        private float seconds;

        /// <summary>Отсчёт с момента подписки; null — не идёт.</summary>
        private GameTimer _timer;

        /// <summary>Время прошло.</summary>
        private bool _elapsed;

        /// <inheritdoc />
        public override bool Check() => _elapsed;

        /// <inheritdoc />
        public override void InitListeners()
        {
            _timer?.Dispose();
            _elapsed = false;
            _timer = new GameTimer(seconds, OnElapsed);
        }

        /// <inheritdoc />
        public override void DisposeListeners()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void OnElapsed()
        {
            _timer = null;
            _elapsed = true;
        }
    }
}
