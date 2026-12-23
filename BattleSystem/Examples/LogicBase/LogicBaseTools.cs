using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.LogicBase
{
    /// <summary>Служебные операции Logic base: сообщения в лог Vortex.</summary>
    internal static class LogicBaseTools
    {
        private const string Source = "BattleSystem.Examples.LogicBase";

        /// <summary>
        /// Ошибка нарушения контракта. Исключений не бросает: вызывающий сам решает, прекращать ли операцию.
        /// </summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
