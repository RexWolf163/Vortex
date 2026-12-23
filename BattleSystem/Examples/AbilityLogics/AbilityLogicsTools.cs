using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics
{
    /// <summary>Служебные операции пакета: сообщения в лог Vortex.</summary>
    internal static class AbilityLogicsTools
    {
        private const string Source = "BattleSystem.Examples.AbilityLogics";

        /// <summary>Ошибка. Исключений не бросает: вызывающий сам решает, прекращать ли операцию</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
