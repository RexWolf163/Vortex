using System;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.Choreography.Items;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.TimeLinks
{
    /// <summary>
    /// Чтец времени для перемещения: пока состояние включено, слушает канал времени и отдаёт объявленное время
    /// соседнему <see cref="MoveToPointSwitch"/> как длительность движения 1 к 1.
    /// </summary>
    /// <remarks>
    /// Время приходит после входа всех осей в точку — сосед к этому моменту уже дал свою команду, чтец её
    /// переотдаёт. Время не объявлено — сосед работает со своим числом; чтеца без сеттера ловит самопроверка
    /// хореографа. Канала нет (хозяин не задан, хореограф не подключён) — чтец молчит.
    /// </remarks>
    [Serializable]
    public sealed class MoveDurationReader : ChoreographyTimeLink
    {
        /// <summary>Время канала, на которое подписан; <c>null</c> — не подписан.</summary>
        private FloatData _time;

        /// <inheritdoc />
        protected internal override ChoreographyTimeLinkRole Role => ChoreographyTimeLinkRole.Reader;

        /// <inheritdoc />
        protected internal override Type NeighborType => typeof(MoveToPointSwitch);

        /// <inheritdoc />
        public override void Set()
        {
            Release();
            var channel = TimeChannel;
            if (channel == null)
                return;
            _time = channel.Time;
            _time.OnUpdate += OnTime;
        }

        /// <inheritdoc />
        public override void DefaultState() => Release();

        /// <inheritdoc />
        public override void Dispose()
        {
            Release();
            base.Dispose();
        }

        private void OnTime(float time)
        {
            if (!ChoreographyTime.IsDeclared(time))
                return;
            if (FindNeighbor() is MoveToPointSwitch neighbor)
                neighbor.Retime(time);
        }

        private void Release()
        {
            if (_time == null)
                return;
            _time.OnUpdate -= OnTime;
            _time = null;
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public override string DropDownItemName => "Time Link: Move Duration Reader";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => WithOwner(new MoveDurationReader());

        /// <inheritdoc />
        public override bool IsValid() => Owner != null;
#endif
    }
}
