using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.Core.ImpactWaveSystem
{
    /// <summary>Служебные операции пакета.</summary>
    internal static class ImpactWaveTools
    {
        /// <summary>Имя источника сообщений в логе.</summary>
        private const string Source = "ImpactWaveSystem";

        /// <summary>
        /// Пишет в лог Vortex ошибку нарушения контракта. Исключений не бросает: вызывающий сам прекращает операцию.
        /// </summary>
        /// <param name="message">Текст ошибки.</param>
        internal static void Error(string message)
        {
            Log.Print(LogLevel.Error, message, Source);
        }
    }
}
