using System.Collections.Generic;

namespace Vortex.Sdk.BannersSystem.Presets
{
    /// <summary>
    /// Текст ошибки числа ассетов <see cref="BannerSetPreset"/>: нужен ровно один. Общий для поиска в редакторе
    /// и загрузчика пакета.
    /// </summary>
    internal static class BannerSetPresetErrors
    {
        /// <summary>
        /// Текст ошибки числа найденных ассетов пресета; ровно один — <c>null</c>.
        /// </summary>
        /// <param name="sources">Найденные ассеты: пути в редакторе или имена при загрузке.</param>
        internal static string CountError(IReadOnlyList<string> sources)
        {
            if (sources.Count == 1)
                return null;
            return sources.Count == 0
                ? "ассет BannerSetPreset в Resources не найден."
                : $"ассетов BannerSetPreset: {sources.Count}, нужен ровно один: {string.Join(", ", sources)}.";
        }
    }
}
