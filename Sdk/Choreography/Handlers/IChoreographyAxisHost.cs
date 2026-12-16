using Vortex.Sdk.Choreography.Abstractions;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Порт хореографа для его осей: сигнал «этап оси завершён», приём объявленного времени точки и канал времени
    /// на чтение для связей оси. Хореограф ставит себя портом каждой своей оси в <c>Awake</c> и снимает в
    /// <c>OnDestroy</c>; обратной ссылки на компонент хореографа у оси нет.
    /// </summary>
    internal interface IChoreographyAxisHost
    {
        /// <summary>Канал времени точки на чтение — для чтецов времени.</summary>
        IChoreographyTimeChannel TimeChannel { get; }

        /// <summary>Этап оси завершён в прогоне (ось зовёт после записи своего <c>StageComplete</c>).</summary>
        /// <param name="axis">Ось.</param>
        void OnAxisStageComplete(ChoreographyAxis axis);

        /// <summary>
        /// Сеттер оси объявил время точки. Вне прогона и для «не объявлено» — без последствий; в прогоне
        /// хореограф держит максимум объявлений этапа.
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        void DeclareTime(float seconds);
    }
}
