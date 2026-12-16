using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Компонент слоя точки «время на этап»: при включении слоя берёт время — значение <see cref="FloatData"/>
    /// хранилища плюс поправка (без хранилища — только поправка) — объявляет его временем точки и держит этап, пока оно
    /// не истечёт. Средство верстальщика, чтобы нарастить жизнь этапа сверх того, что дают остальные компоненты слоя.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Время читается один раз при включении слоя; итог меньше 0 — 0. Отсчёт — игровое время
    /// (<see cref="GameTimer"/>, на паузе игры заморожен).</item>
    /// <item>Хранилище задано, но <see cref="FloatData"/> не отдаёт — ошибка в лог, время не объявляется, этап
    /// отпускается в ближайшей волне <c>TimeController</c> (точку не держит).</item>
    /// <item>Объявление времени можно выключить (<see cref="declareTime"/>) — тогда компонент только держит этап.
    /// Держание этапа выключается общей настройкой держателя: тогда компонент только объявляет время.</item>
    /// <item>Хранилище, которое само держит этап (например, <c>SpineSequence</c>), читается до или после него — порядок
    /// включения компонентов слоя не важен: длительность у последовательности считается при запросе.</item>
    /// <item>Выключение слоя снимает отсчёт.</item>
    /// </list>
    /// </remarks>
    public sealed class StageTimeFromData : ChoreographyStageItem
    {
        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Необязательное хранилище времени (FloatData): задано — время = его значение + поправка.")]
        private MonoBehaviour source;

        [SerializeField, InfoBox("$GetSecondsInfo")]
        [Tooltip("Без хранилища — время этапа, секунды. С хранилищем — поправка к его значению, секунды.")]
        private float seconds;

        [SerializeField, Tooltip("Объявить итог временем точки (для движений, берущих длительность из канала).")]
        private bool declareTime = true;

        /// <summary>Отсчёт времени этапа; не идёт — <c>null</c>.</summary>
        private GameTimer _timer;

        /// <inheritdoc />
        public override bool DeclaresStageTime => declareTime;

        /// <inheritdoc />
        protected override void Begin()
        {
            Stop();
            if (!TryResolveSeconds(out var time))
            {
                TimeController.Call(Complete, this);
                return;
            }

            if (declareTime)
                DeclareTime(time);
            _timer = new GameTimer(time, OnElapsed);
        }

        /// <inheritdoc />
        protected override void End() => Stop();

        private void OnDestroy() => Stop();

        private void OnElapsed()
        {
            Stop();
            Complete();
        }

        /// <summary>
        /// Время этапа: без хранилища — поправка; с хранилищем — его <see cref="FloatData"/> плюс поправка. Итог меньше
        /// 0 — 0. Хранилище не отдаёт <see cref="FloatData"/> — ошибка в лог и <c>false</c>.
        /// </summary>
        private bool TryResolveSeconds(out float time)
        {
            time = Math.Max(0f, seconds);
            if (source == null)
                return true;

            var data = source is IDataStorage storage ? storage.GetData<FloatData>() : null;
            if (data == null)
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] StageTimeFromData «{name}»: хранилище времени не отдаёт FloatData — время " +
                    "этапа не задано, этап отпущен.", this);
                return false;
            }

            time = Math.Max(0f, data.Value + seconds);
            return true;
        }

        private void Stop()
        {
            _timer?.Dispose();
            _timer = null;
            TimeController.RemoveCall(this);
        }

#if UNITY_EDITOR
        private string GetSecondsInfo() => source == null
            ? $"Время этапа: {Math.Max(0f, seconds)} с."
            : $"Время этапа: значение FloatData хранилища {(seconds >= 0 ? "+" : "−")} {Math.Abs(seconds)} с " +
              "(поправка). Итог меньше 0 — 0. Хранилище не отдаёт FloatData — время не задаётся, этап отпускается.";
#endif
    }
}
