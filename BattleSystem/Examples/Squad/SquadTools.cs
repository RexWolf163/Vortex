using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Squad
{
    /// <summary>Служебные операции пакета отряда: сообщения в лог Vortex.</summary>
    internal static class SquadTools
    {
        private const string Source = "BattleSystem.Examples.Squad";

        /// <summary>Ошибка операции. Исключений не бросает: вызывающий сам прекращает операцию.</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
