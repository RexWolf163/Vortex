namespace Vortex.Core.ResourceSyncSystem.Model.Enums
{
    /// <summary>
    /// Запускать ли провайдер ещё и автоматически — один раз за запуск приложения, когда готовы кэш и сеть.
    /// По запросу провайдер запускается при любом значении.
    /// </summary>
    /// <remarks>Значения хранятся в ассете числом: после релиза их не переставлять и не перенумеровывать.</remarks>
    public enum ResourceLaunchMode
    {
        /// <summary>Только по запросу. Значение по умолчанию: новый провайдер сам не запускается.</summary>
        OnRequest = 0,

        /// <summary>По запросу и один раз при старте приложения.</summary>
        OnStartAndRequest = 1
    }
}
