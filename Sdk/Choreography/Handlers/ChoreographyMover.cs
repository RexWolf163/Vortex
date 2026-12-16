using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Исполнитель движения: двигает <see cref="target"/> (внутреннюю часть объекта; корень остаётся на месте)
    /// к точке по кривой доли пути за игровое время — от текущего места или от заданной точки старта (мгновенный перенос
    /// в неё). Одна команда за раз; состояние движения — только здесь. Режим «только высота» (<see cref="verticalOnly"/>)
    /// меняет лишь локальный Y цели — для подъёма содержимого над контейнером, который ведёт другой исполнитель.
    /// </summary>
    /// <remarks>
    /// Каждый кадр точка читается в мировых координатах и переводится в локальные координаты родителя
    /// <see cref="target"/> — смещение или масштаб контейнера посреди движения не сбивают. Отсчёт — <see cref="GameTimer"/>:
    /// пауза игры останавливает движение, после — с того же места. Новая команда — от текущего места, колбэк прежней
    /// теряется. Длительность 0 и меньше — позиция ставится в ближайшей волне <see cref="TimeController"/>
    /// (не синхронно). Прибытие — точно в точку, затем колбэк. Выключение — останов без колбэка; команда выключенному
    /// исполнителю — ошибка в лог, команда отброшена (этап завершит клапан).
    /// Уничтоженная точка посреди движения — ошибка в лог и останов.
    /// </remarks>
    public class ChoreographyMover : MonoBehaviour
    {
        [SerializeField, Required, Tooltip("Что двигаем — внутренняя часть объекта; корень остаётся на месте.")]
        [InfoBox("Двигает только исполнитель: аниматор или твин на позиции target будут его перебивать.")]
        private Transform target;

        [SerializeField, Tooltip("Только высота: меняется локальный Y цели, X и Z остаются на месте — например, " +
                                 "подъём содержимого над контейнером, который сам стоит на полу.")]
        private bool verticalOnly;

        private IMoveTarget _point;
        private AnimationCurve _curve;
        private float _seconds;
        private Vector3 _from;
        private GameTimer _timer;
        private Action _onArrived;

        /// <summary>Идёт покадровое движение (отсчёт больше нуля).</summary>
        private bool _moving;

        /// <summary>
        /// Двигать к точке: прежняя команда снимается (её колбэк теряется), старт — с текущего места.
        /// Исполнитель выключен (компонент или объект в иерархии) — ошибка в лог, команда отброшена, колбэка не будет.
        /// Проверка — <c>enabled</c> и <c>activeInHierarchy</c>, не <c>isActiveAndEnabled</c>: при активации объекта
        /// он ложен до <c>OnEnable</c> исполнителя, а команда может прийти раньше.
        /// </summary>
        /// <param name="point">Точка — мировая позиция, читается каждый кадр.</param>
        /// <param name="curve">Доля пути по доле времени (0..1).</param>
        /// <param name="seconds">Длительность, игровые секунды; 0 и меньше — сразу в точку (в ближайшей волне).</param>
        /// <param name="onArrived">Колбэк прибытия.</param>
        /// <param name="from">Точка старта: задана — объект сразу ставится в неё и движется оттуда; <c>null</c> — с
        /// текущего места.</param>
        public void Move(IMoveTarget point, AnimationCurve curve, float seconds, Action onArrived,
            IMoveTarget from = null)
        {
            if (!enabled || !gameObject.activeInHierarchy)
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] исполнитель «{name}» выключен — команда движения отброшена.", this);
                Stop();
                return;
            }

            Release();
            _point = point;
            _curve = curve;
            _seconds = seconds;
            _onArrived = onArrived;
            // Точка старта — мгновенный перенос в неё, движение оттуда
            if (from != null)
                Place(ToLocal(from.WorldPosition));
            _from = target.localPosition;

            if (seconds <= 0f)
            {
                TimeController.Accumulate(Arrive, this);
                return;
            }

            _timer = new GameTimer(seconds, Arrive);
            _moving = true;
        }

        /// <summary>Остановить движение на месте; колбэка не будет.</summary>
        public void Stop()
        {
            Release();
            _point = null;
            _curve = null;
            _onArrived = null;
        }

        private void OnDisable() => Stop();

        private void Update()
        {
            if (!_moving)
                return;
            if (IsPointLost())
                return;

            var progress = Mathf.Clamp01(_timer.Elapsed / _seconds);
            Place(Vector3.LerpUnclamped(_from, ToLocal(_point.WorldPosition), _curve.Evaluate(progress)));
        }

        /// <summary>Прибытие: точно в точку, затем колбэк команды.</summary>
        private void Arrive()
        {
            _moving = false;
            _timer = null;
            if (IsPointLost())
                return;

            Place(ToLocal(_point.WorldPosition));
            var onArrived = _onArrived;
            _point = null;
            _curve = null;
            _onArrived = null;
            onArrived?.Invoke();
        }

        /// <summary>Точка — уничтоженный объект Unity: ошибка в лог и останов.</summary>
        private bool IsPointLost()
        {
            if (_point is not Object unityPoint || unityPoint != null)
                return false;

            Log.Print(LogLevel.Error, $"[Choreography] исполнитель «{name}»: точка движения уничтожена — останов.", this);
            Stop();
            return true;
        }

        /// <summary>Поставить цель в локальную позицию; режим «только высота» — меняется лишь Y.</summary>
        private void Place(Vector3 local)
        {
            if (verticalOnly)
            {
                var current = target.localPosition;
                local = new Vector3(current.x, local.y, current.z);
            }

            target.localPosition = local;
        }

        private Vector3 ToLocal(Vector3 world)
        {
            var parent = target.parent;
            return parent != null ? parent.InverseTransformPoint(world) : world;
        }

        private void Release()
        {
            _moving = false;
            _timer?.Dispose();
            _timer = null;
            TimeController.RemoveCall(this);
        }
    }
}
