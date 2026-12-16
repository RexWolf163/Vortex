using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.EditorTools.Attributes;
using Timer = Vortex.Unity.AppSystem.System.TimeSystem.Timer;

namespace Vortex.Sdk.Core.UIHandlers
{
    /// <summary>Время отсчёта отложенного события.</summary>
    public enum DelayTimerMode
    {
        /// <summary>Реальное время: пауза игры отсчёт не останавливает.</summary>
        Real = 0,

        /// <summary>Игровое время (<see cref="GameTimer"/>): на паузе игры отсчёт заморожен.</summary>
        Game = 1
    }

    /// <summary>
    /// Отложенное событие: включение объекта запускает отсчёт, по его концу — <see cref="onElapsed"/> (один раз на
    /// включение).
    /// <list type="bullet">
    /// <item>Время — <see cref="seconds"/>. Задано хранилище <see cref="secondsSource"/> — значение его
    /// <see cref="FloatData"/> на момент включения плюс <see cref="seconds"/> как поправка (может быть отрицательной).
    /// Итог меньше 0 — 0. Хранилище задано, но <see cref="FloatData"/> не отдаёт — ошибка в лог, отсчёта и события
    /// нет.</item>
    /// <item>Отсчёт — реальное время (<see cref="Timer"/>) или игровое (<see cref="GameTimer"/>, на паузе игры
    /// заморожен), см. <see cref="timerMode"/>.</item>
    /// <item>Выключение объекта снимает отсчёт: события не будет. Время, изменившееся в хранилище во время отсчёта,
    /// на идущий отсчёт не влияет.</item>
    /// <item>Событие никогда не вызывается синхронно из включения: при времени 0 — в ближайшей волне
    /// <c>TimeController</c>.</item>
    /// </list>
    /// </summary>
    public class DelayedEventHandler : MonoBehaviour
    {
        [SerializeField, InfoBox("$GetSecondsInfo")]
        [Tooltip("Без хранилища времени — задержка, секунды. С хранилищем — поправка к его значению, секунды.")]
        private float seconds = 1f;

        [SerializeField, InfoBox("$GetModeInfo")]
        private DelayTimerMode timerMode = DelayTimerMode.Game;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Необязательное хранилище времени (FloatData): задано — задержка = его значение при включении + " +
                 "поправка из поля времени.")]
        private MonoBehaviour secondsSource;

        [SerializeField, Tooltip("Вызывается по истечении задержки.")]
        private UnityEvent onElapsed = new();

        /// <summary>Отсчёт реального времени; не идёт — <c>null</c>.</summary>
        private Timer _realTimer;

        /// <summary>Отсчёт игрового времени; не идёт — <c>null</c>.</summary>
        private GameTimer _gameTimer;

        private void OnEnable()
        {
            Stop();
            if (!TryResolveSeconds(out var delay))
                return;
            if (timerMode == DelayTimerMode.Game)
                _gameTimer = new GameTimer(delay, OnElapsed);
            else
                _realTimer = new Timer(delay, OnElapsed);
        }

        private void OnDisable() => Stop();

        private void OnElapsed()
        {
            Stop();
            onElapsed.Invoke();
        }

        /// <summary>
        /// Задержка: без хранилища — своя; с хранилищем — его <see cref="FloatData"/> плюс поправка. Итог меньше 0 — 0.
        /// Хранилище не отдаёт <see cref="FloatData"/> — ошибка в лог и <c>false</c>: отсчёта и события нет.
        /// </summary>
        private bool TryResolveSeconds(out float delay)
        {
            delay = Math.Max(0f, seconds);
            if (secondsSource == null)
                return true;

            var data = secondsSource is IDataStorage storage ? storage.GetData<FloatData>() : null;
            if (data == null)
            {
                Debug.LogError($"[DelayedEventHandler] «{name}»: хранилище времени не отдаёт FloatData — " +
                               "отсчёта и события не будет.", this);
                return false;
            }

            delay = Math.Max(0f, data.Value + seconds);
            return true;
        }

        private void Stop()
        {
            _realTimer?.Dispose();
            _realTimer = null;
            _gameTimer?.Dispose();
            _gameTimer = null;
        }

#if UNITY_EDITOR
        private string GetSecondsInfo() => secondsSource == null
            ? $"Задержка: {Math.Max(0f, seconds)} с."
            : $"Задержка: значение FloatData хранилища времени {(seconds >= 0 ? "+" : "−")} {Math.Abs(seconds)} с " +
              "(поправка). Итог меньше 0 — 0. Хранилище не отдаёт FloatData — события не будет.";

        private string GetModeInfo() => timerMode == DelayTimerMode.Game
            ? "Игровое время: на паузе игры отсчёт заморожен, после снятия паузы досчитывается остаток."
            : "Реальное время: пауза игры отсчёт не останавливает.";
#endif
    }
}
