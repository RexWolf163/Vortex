using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Character
{
    /// <summary>Служебные операции пакета персонажей: сообщения в лог Vortex.</summary>
    internal static class CharacterTools
    {
        private const string Source = "BattleSystem.Examples.Character";

        /// <summary>Ошибка операции. Исключений не бросает: вызывающий сам прекращает операцию.</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
