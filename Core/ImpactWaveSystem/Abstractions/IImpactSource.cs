namespace Vortex.Core.ImpactWaveSystem.Abstractions
{
    /// <summary>Участник, несущий логику воздействия — капсулу.</summary>
    public interface IImpactSource : IImpactParticipant
    {
        /// <summary>
        /// Капсула источника. <c>null</c> — капсулы нет: вызов корня или запрос с таким источником отклоняется с ошибкой в
        /// лог. Читается один раз, при приёме корня или запроса: кадр исполнится с ней, даже если источник её сменит.
        /// </summary>
        IImpactCapsule Capsule { get; }
    }
}
