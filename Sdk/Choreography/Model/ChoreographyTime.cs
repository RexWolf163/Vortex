namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Сторож «время точки не объявлено» и предикат объявленности значения канала времени.
    /// Значение <see cref="NotDeclared"/> — <c>NaN</c>: сравнение через <c>==</c> всегда ложно,
    /// проверять только через <see cref="IsDeclared"/>. Максимум из значений канала брать только
    /// среди объявленных: <c>Math.Max(NaN, x)</c> возвращает <c>NaN</c>.
    /// Канал создаётся со значением <see cref="NotDeclared"/> (<c>default(float)</c> = 0 читается как объявленное).
    /// </summary>
    public static class ChoreographyTime
    {
        /// <summary>
        /// Значение канала «время не объявлено».
        /// </summary>
        public const float NotDeclared = float.NaN;

        /// <summary>
        /// Объявлено ли время точки.
        /// </summary>
        /// <param name="time">Значение канала времени, секунды.</param>
        public static bool IsDeclared(float time) => !float.IsNaN(time);
    }
}
