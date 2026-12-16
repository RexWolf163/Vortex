using System;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Choreography.Links;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Элемент состояния «двигаться к точке»: <c>Set</c> даёт команду исполнителю — точка, кривая, длительность
    /// (своя или от чтеца времени), необязательная точка старта (<see cref="from"/>: мгновенный перенос в неё, затем
    /// движение); прибытие вызывает <see cref="onArrived"/>, пока состояние включено.
    /// О канале времени не знает.
    /// </summary>
    /// <remarks>
    /// <c>DefaultState</c> — только отписка от прибытия: движение продолжается до следующей команды исполнителю.
    /// Исполнитель и точка разрешаются на каждой команде (исполнитель — прямая ссылка или запасное
    /// <see cref="IDataStorage"/>; точка — <see cref="IDataStorage"/>, отдающее <see cref="IMoveTarget"/>).
    /// Вне Play Mode <c>Set</c> ничего не делает.
    /// </remarks>
    [Serializable]
    public sealed class MoveToPointSwitch : StateItem
    {
        [SerializeField, Tooltip("Исполнитель движения. Не задан — берётся из хранилища.")]
        private ChoreographyMover mover;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Запасное хранилище, отдающее исполнителя (ChoreographyMover).")]
        private MonoBehaviour moverStorage;

        [SerializeField, ClassFilter(typeof(IDataStorage)), Tooltip("Хранилище точки (IMoveTarget).")]
        private MonoBehaviour point;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Хранилище точки старта (IMoveTarget): задано — объект сразу переносится в неё и движется оттуда; " +
                 "не задано — от текущего места.")]
        private MonoBehaviour from;

        [SerializeField, Tooltip("Доля пути по доле времени: обе оси 0..1.")]
        private AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [SerializeField, Min(0), Tooltip("Длительность, игровые секунды; 0 — сразу в точку. При чтеце времени — " +
                                         "задаёт чтец.")]
        private float seconds;

        [SerializeField, Tooltip("Вызывается по прибытии, пока состояние включено.")]
        private UnityEvent onArrived = new();

        /// <summary>Состояние включено: между <c>Set</c> и <c>DefaultState</c>.</summary>
        private bool _active;

        /// <inheritdoc />
        public override void Set()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            _active = true;
            Command(seconds);
        }

        /// <inheritdoc />
        public override void DefaultState() => _active = false;

        /// <inheritdoc />
        public override void Dispose()
        {
            _active = false;
            base.Dispose();
        }

        /// <summary>
        /// Переотдать команду с длительностью канала (чтец времени, после входа всех осей в точку): исполнитель начинает
        /// с текущего места (с точкой старта — снова из неё), прибытие прежней команды не сообщается.
        /// </summary>
        /// <param name="duration">Длительность, игровые секунды.</param>
        internal void Retime(float duration) => Command(duration);

        private void Command(float duration)
        {
            var executor = ChoreographySourceLink.Resolve<ChoreographyMover>(mover, moverStorage);
            var target = point != null ? ((IDataStorage)point).GetData<IMoveTarget>() : null;
            // Точка старта задана, но хранилище её не отдаёт — та же ошибка, что и без точки
            var start = from != null ? ((IDataStorage)from).GetData<IMoveTarget>() : null;
            if (executor == null || target == null || (from != null && start == null))
            {
                var missing = executor == null ? "исполнитель" : target == null ? "точка" : "точка старта";
                Log.Print(LogLevel.Error, $"[Choreography] MoveToPointSwitch: не найден(а) {missing} — команды нет.",
                    null);
                return;
            }

            executor.Move(target, curve, duration, OnArrived, start);
        }

        private void OnArrived()
        {
            if (_active)
                onArrived.Invoke();
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public override string DropDownItemName => "Move To Point";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => new MoveToPointSwitch
        {
            mover = mover,
            moverStorage = moverStorage,
            point = point,
            from = from,
            curve = new AnimationCurve(curve.keys),
            seconds = seconds,
            onArrived = onArrived
        };

        /// <inheritdoc />
        public override bool IsValid() => (mover != null || moverStorage != null) && point != null;
#endif
    }
}
