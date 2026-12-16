using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Choreography.Links;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Компонент слоя точки «двигаться к точке»: при включении слоя даёт команду исполнителю — точка, кривая,
    /// длительность (своя или время точки из канала), необязательная точка старта (мгновенный перенос в неё, затем
    /// движение). Держит этап до прибытия.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Длительность из канала (<see cref="durationFromChannel"/>): команда сразу даётся со своей длительностью,
    /// а когда хореограф опубликует время точки — переотдаётся с ним (с точкой старта — снова из неё).</item>
    /// <item>Выключение слоя — только отписка от прибытия и канала: движение продолжается до следующей команды
    /// исполнителю.</item>
    /// <item>Исполнитель и точка разрешаются на каждой команде (исполнитель — прямая ссылка или запасное
    /// <see cref="IDataStorage"/>; точка — <see cref="IDataStorage"/>, отдающее <see cref="IMoveTarget"/>). Не найдены —
    /// ошибка в лог, команды нет; этап держится до клапана.</item>
    /// </list>
    /// </remarks>
    public sealed class MoveToPoint : ChoreographyStageItem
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

        [SerializeField, Min(0), Tooltip("Длительность, игровые секунды; 0 — сразу в точку.")]
        private float seconds;

        [SerializeField, Tooltip("Длительность — время точки из канала (объявляет другой компонент слоя). Пока его " +
                                 "нет — своя длительность.")]
        private bool durationFromChannel;

        /// <summary>Канал времени, на который подписан компонент; <c>null</c> — не подписан.</summary>
        private FloatData _time;

        /// <inheritdoc />
        public override bool ReadsStageTime => durationFromChannel;

        /// <inheritdoc />
        protected override void Begin()
        {
            if (durationFromChannel)
            {
                _time = TimeChannel?.Time;
                if (_time != null)
                    _time.OnUpdate += OnTime;
            }

            Command(seconds);
        }

        /// <inheritdoc />
        protected override void End()
        {
            if (_time == null)
                return;
            _time.OnUpdate -= OnTime;
            _time = null;
        }

        /// <summary>Время точки опубликовано — переотдать команду с ним; очистку канала пропустить.</summary>
        private void OnTime(float time)
        {
            if (ChoreographyTime.IsDeclared(time))
                Command(time);
        }

        private void Command(float duration)
        {
            var executor = ChoreographySourceLink.Resolve<ChoreographyMover>(mover, moverStorage);
            var target = point != null ? ((IDataStorage)point).GetData<IMoveTarget>() : null;
            // Точка старта задана, но хранилище её не отдаёт — та же ошибка, что и без точки
            var start = from != null ? ((IDataStorage)from).GetData<IMoveTarget>() : null;
            if (executor == null || target == null || (from != null && start == null))
            {
                var missing = executor == null ? "исполнитель" : target == null ? "точка" : "точка старта";
                Log.Print(LogLevel.Error, $"[Choreography] MoveToPoint «{name}»: не найден(а) {missing} — команды нет.",
                    this);
                return;
            }

            executor.Move(target, curve, duration, OnArrived, start);
        }

        private void OnArrived()
        {
            if (IsRunning)
                Complete();
        }
    }
}
