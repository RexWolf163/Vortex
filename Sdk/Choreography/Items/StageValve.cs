using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Аварийный клапан этапа: если этап оси не завершился штатно за <see cref="seconds"/> игровых секунд,
    /// пишет одну ошибку в лог (ось, точка, сколько ждали) и завершает этап оси сам.
    /// </summary>
    /// <remarks>
    /// <c>Set</c> запускает <see cref="GameTimer"/> (на паузе игры отсчёт заморожен) и подписывается на
    /// <c>StageComplete</c> хозяина: штатное завершение снимает отсчёт. Время 0 и меньше — срабатывание в ближайшей
    /// волне <see cref="TimeController"/>, не синхронно. <c>DefaultState</c> снимает отсчёт и подписку.
    /// Срабатывание при оси вне прогона (останов, конец цепочки, возврат в начальную точку) или при уже завершённом
    /// этапе — молча: оси остаются в состояниях, их отсчёт ошибкой вёрстки не считается.
    /// Хозяина проставляет кнопка «Настроить свитчер» оси. Вне Play Mode <c>Set</c> ничего не делает.
    /// </remarks>
    [Serializable]
    public sealed class StageValve : StateItem
    {
        [SerializeField, Tooltip("Ось-хозяин: её этап клапан завершает.")]
        private ChoreographyAxis owner;

        [SerializeField, Min(0)]
        [InfoBox("Клапан срабатывает, только если этап не завершился штатно; срабатывание — ошибка вёрстки " +
                 "(запись в лог). Время — игровые секунды, на паузе игры отсчёт заморожен.")]
        private float seconds = 10f;

        /// <summary>Отсчёт текущего этапа; null — не идёт.</summary>
        private GameTimer _timer;

        /// <summary>Подписан на <c>StageComplete</c> хозяина.</summary>
        private bool _subscribed;

        /// <inheritdoc />
        public override void Set()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            Release();
            if (owner == null)
            {
                Log.Print(LogLevel.Error, "[Choreography] клапан: ось-хозяин не задана — отсчёт не запущен.", null);
                return;
            }

            owner.StageComplete.OnUpdate += OnStageUpdate;
            _subscribed = true;

            if (seconds > 0f)
                _timer = new GameTimer(seconds, Fire);
            else
                TimeController.Accumulate(Fire, this);
        }

        /// <inheritdoc />
        public override void DefaultState() => Release();

        /// <inheritdoc />
        public override void Dispose()
        {
            Release();
            base.Dispose();
        }

        /// <summary>Этап завершён штатно — отсчёт снимается.</summary>
        private void OnStageUpdate(bool complete)
        {
            if (complete)
                StopCountdown();
        }

        /// <summary>
        /// Срабатывание: ось вне прогона (останов, конец цепочки, возврат в начальную точку) или этап уже завершён —
        /// молча; иначе ошибка в лог и завершение этапа оси.
        /// </summary>
        private void Fire()
        {
            _timer = null;
            if (!owner.InRun || owner.StageComplete.Value)
                return;

            Log.Print(LogLevel.Error,
                $"[Choreography] клапан: ось «{owner.name}», точка «{owner.CurrentPointName}» — этап не завершился " +
                $"за {seconds} с игрового времени, завершён клапаном.", owner);
            owner.OnValveFired();
            owner.CompleteStage();
        }

        private void StopCountdown()
        {
            _timer?.Dispose();
            _timer = null;
            TimeController.RemoveCall(this);
        }

        private void Release()
        {
            StopCountdown();
            if (!_subscribed)
                return;
            owner.StageComplete.OnUpdate -= OnStageUpdate;
            _subscribed = false;
        }

#if UNITY_EDITOR
        /// <summary>Ось-хозяин — для самопроверки хореографа.</summary>
        internal ChoreographyAxis Owner => owner;

        /// <inheritdoc />
        public override string DropDownItemName => "Stage Valve";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => new StageValve { owner = owner, seconds = seconds };

        /// <inheritdoc />
        public override bool IsValid() => owner != null;
#endif
    }
}
