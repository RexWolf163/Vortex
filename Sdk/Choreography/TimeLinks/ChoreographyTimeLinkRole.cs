namespace Vortex.Sdk.Choreography.TimeLinks
{
    /// <summary>
    /// Роль элемента связи с каналом времени точки.
    /// </summary>
    public enum ChoreographyTimeLinkRole
    {
        /// <summary>
        /// Объявляет время точки по соседу.
        /// </summary>
        Setter,

        /// <summary>
        /// Подстраивает соседа под время точки.
        /// </summary>
        Reader,

        /// <summary>
        /// Болванка: точка объявлена без своего времени, соседа нет.
        /// </summary>
        Dummy
    }
}
