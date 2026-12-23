using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Battle
{
    /// <summary>Служебные операции боя: сообщения в лог Vortex.</summary>
    internal static class BattleTools
    {
        private const string Source = "BattleSystem.Examples.Battle";

        /// <summary>Ошибка: нарушен контракт или операция отклонена. Исключений не бросает</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);

        /// <summary>Предупреждение: операция выполнена, но, вероятно, не так, как ждали</summary>
        /// <param name="message">Текст предупреждения</param>
        internal static void Warning(string message) => Log.Print(LogLevel.Warning, message, Source);

        /// <summary>Сообщение о штатном ходе боя</summary>
        /// <param name="message">Текст сообщения</param>
        internal static void Info(string message) => Log.Print(LogLevel.Common, message, Source);
    }
}
