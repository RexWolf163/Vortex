using System;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.Core.GameCore
{
    /// <summary>
    /// Разовый отсчёт длительности игровых секунд с колбэком: на паузе игры (<see cref="GameStates.Paused"/>
    /// в <see cref="GameController"/>) отсчёт заморожен, после — досчитывается остаток.
    /// Внутри — <see cref="Timer"/> (композиция: пауза и продление наружу не выходят).
    /// </summary>
    /// <remarks>
    /// Отсчёт начинается в конструкторе; текущая пауза применяется сразу. Колбэк никогда не вызывается
    /// синхронно в конструкторе — при длительности 0 он приходит в ближайшей волне <see cref="TimeController"/>,
    /// а если игра на паузе в момент создания — после снятия паузы.
    /// По истечении объект сперва освобождается, затем вызывает колбэк: изнутри колбэка можно вызвать
    /// <see cref="Dispose"/> (пусто) и создать новый таймер. Новый отсчёт — новый объект.
    /// Владелец обязан вызвать <see cref="Dispose"/> до своей смерти: подписка на статическое событие
    /// удерживает колбэк и его владельца.
    /// Известное ограничение редактора (унаследовано от <see cref="Timer"/>): пауза редактора, затем пауза игры,
    /// затем снятие паузы редактора — отсчёт возобновится при игре на паузе.
    /// </remarks>
    public sealed class GameTimer : IDisposable
    {
        private readonly Timer _timer;
        private Action _onRunOut;
        private bool _released;

        /// <summary>
        /// Прошедшие игровые секунды отсчёта; на паузе заморожены. После истечения или <see cref="Dispose"/> —
        /// полная длительность.
        /// </summary>
        public float Elapsed => (float)_timer.GetTimePassed().TotalSeconds;

        /// <summary>
        /// Запускает отсчёт.
        /// </summary>
        /// <param name="seconds">Длительность, игровые секунды.</param>
        /// <param name="onRunOut">Колбэк по истечении.</param>
        public GameTimer(float seconds, Action onRunOut)
        {
            _onRunOut = onRunOut;
            _timer = new Timer(seconds, OnRunOut);
            GameController.OnGameStateChanged += OnGameStateChanged;
            OnGameStateChanged();
        }

        /// <summary>
        /// Останавливает отсчёт и освобождает подписку; колбэка не будет. Идемпотентно.
        /// </summary>
        public void Dispose() => Release();

        /// <summary>
        /// Пауза игры — отсчёт заморожен; игра снова идёт — остаток досчитывается.
        /// Отписанный обработчик может ещё раз прийти в текущей рассылке (снимок списка) — после освобождения ничего не делает.
        /// </summary>
        private void OnGameStateChanged()
        {
            if (_released)
                return;
            if (GameController.GetState() == GameStates.Paused)
                _timer.SetPause();
            else
                _timer.Resume();
        }

        private void OnRunOut()
        {
            var onRunOut = _onRunOut;
            Release();
            onRunOut?.Invoke();
        }

        private void Release()
        {
            if (_released)
                return;
            _released = true;
            GameController.OnGameStateChanged -= OnGameStateChanged;
            _timer.Dispose();
            _onRunOut = null;
        }
    }
}
