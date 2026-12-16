using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.Choreography.Abstractions;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Компонент слоя точки хореографии (<see cref="ChoreographyPoint"/>): работает, пока хореограф держит слой
    /// включённым. Включение слоя хореографом — <see cref="Begin"/>, выключение (смена точки, выключение пешки) —
    /// <see cref="End"/>: наследник освобождает в нём всё, что взял (таймеры, подписки, команды).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Включение, которое не делал хореограф (объект включили с уже активным слоем, слой включили вручную), —
    /// компонент молчит: <see cref="Begin"/> не вызывается.</item>
    /// <item>Держатель этапа (<see cref="holdStage"/> и <see cref="CanHoldStage"/>): точка не завершится, пока компонент
    /// не вызовет <see cref="Complete"/> (или не сработает клапан точки). Не держатель — на завершение точки не влияет.
    /// Выключенный компонент и компонент на выключенном дочернем объекте слоя в точке не участвуют.</item>
    /// <item>Время точки объявляется синхронно из <see cref="Begin"/> (<see cref="DeclareTime"/>); хореограф берёт
    /// максимум и публикует его в канал (<see cref="TimeChannel"/>) после включения слоя целиком.</item>
    /// <item>Наследник не объявляет свои <c>OnEnable</c>/<c>OnDisable</c> — только <see cref="Begin"/>/<see cref="End"/>.</item>
    /// </list>
    /// </remarks>
    public abstract class ChoreographyStageItem : MonoBehaviour
    {
        [SerializeField, ShowIf(nameof(CanHoldStage))]
        [Tooltip("Держать этап: точка не завершится, пока компонент не закончит своё действие.")]
        private bool holdStage = true;

        /// <summary>Хореограф-владелец; ищется по родителям при первом обращении.</summary>
        private Choreographer _host;

        /// <summary>Работает: <see cref="Begin"/> был, <see cref="End"/> ещё нет.</summary>
        private bool _begun;

        /// <summary>Держит этап текущей точки — до <see cref="Complete"/> или выключения.</summary>
        private bool _holding;

        /// <summary>Компонент умеет держать этап. Мгновенные действия (без окончания) — <c>false</c>.</summary>
        protected virtual bool CanHoldStage => true;

        /// <summary>Держит этап по настройке.</summary>
        public bool HoldsStage => holdStage && CanHoldStage;

        /// <summary>Объявляет время точки — для самопроверки хореографа.</summary>
        public virtual bool DeclaresStageTime => false;

        /// <summary>Берёт длительность из канала времени точки — для самопроверки хореографа.</summary>
        public virtual bool ReadsStageTime => false;

        /// <summary>Хореограф-владелец; нет — <c>null</c>.</summary>
        protected Choreographer Host => _host != null ? _host : _host = GetComponentInParent<Choreographer>(true);

        /// <summary>Канал времени точки на чтение; хореографа нет — <c>null</c>.</summary>
        protected IChoreographyTimeChannel TimeChannel => Host != null ? Host.TimeChannel : null;

        /// <summary>Работает: слой включён хореографом.</summary>
        protected bool IsRunning => _begun;

        private void OnEnable()
        {
            var host = Host;
            if (host == null || !host.IsActivating(this))
                return;

            _begun = true;
            _holding = HoldsStage && host.HoldStage(this);
            Begin();
        }

        private void OnDisable()
        {
            if (!_begun)
                return;
            _begun = false;
            _holding = false;
            End();
        }

        /// <summary>
        /// Действие компонента закончено: держатель отпускает этап точки. Не держатель, повторный вызов и вызов после
        /// выключения ничего не делают.
        /// </summary>
        protected void Complete()
        {
            if (!_holding)
                return;
            _holding = false;
            Host.ReleaseStage(this);
        }

        /// <summary>Объявить время точки — синхронно из <see cref="Begin"/>; вне прогона без последствий.</summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        protected void DeclareTime(float seconds) => Host?.DeclareTime(seconds);

        /// <summary>Слой включён хореографом: начать действие.</summary>
        protected abstract void Begin();

        /// <summary>Слой выключен: освободить всё, что взято в <see cref="Begin"/>. Завершения этапа не будет.</summary>
        protected abstract void End();
    }
}
