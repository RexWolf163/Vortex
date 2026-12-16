using System;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Элемент состояния «выдержка»: <c>Set</c> запускает отсчёт <see cref="seconds"/> игровых секунд, по истечении —
    /// <see cref="onElapsed"/> (обычно <c>CompleteStage</c> оси). Ничего другого не меняет — этап просто держится заданное
    /// время. Ставится в паре с болванкой времени (<c>DummyTimeLink</c>): время точки не объявляет.
    /// </summary>
    /// <remarks>
    /// Отсчёт — <see cref="GameTimer"/>: пауза игры его замораживает. Колбэк никогда не синхронен с <c>Set</c> — при
    /// длительности 0 приходит в ближайшей волне <c>TimeController</c>. <c>DefaultState</c> (выход из состояния) и
    /// <c>Dispose</c> снимают отсчёт — колбэка не будет. Вне Play Mode <c>Set</c> ничего не делает.
    /// </remarks>
    [Serializable]
    public sealed class TimeHold : StateItem
    {
        [SerializeField, Min(0), Tooltip("Выдержка, игровые секунды.")]
        private float seconds = 0.4f;

        [SerializeField, Tooltip("Вызывается по истечении выдержки, пока состояние включено.")]
        private UnityEvent onElapsed = new();

        /// <summary>Идущий отсчёт; нет — <c>null</c>.</summary>
        private GameTimer _timer;

        /// <inheritdoc />
        public override void Set()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            Release();
            _timer = new GameTimer(seconds, OnElapsed);
        }

        /// <inheritdoc />
        public override void DefaultState() => Release();

        /// <inheritdoc />
        public override void Dispose()
        {
            Release();
            base.Dispose();
        }

        private void OnElapsed()
        {
            _timer = null;
            onElapsed.Invoke();
        }

        private void Release()
        {
            _timer?.Dispose();
            _timer = null;
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public override string DropDownItemName => "Time Hold";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => new TimeHold { seconds = seconds, onElapsed = onElapsed };

        /// <inheritdoc />
        public override bool IsValid() => true;
#endif
    }
}
