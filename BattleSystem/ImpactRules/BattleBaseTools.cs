using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.ImpactRules
{
    /// <summary>Служебные операции основы: сообщения в лог Vortex.</summary>
    internal static class BattleBaseTools
    {
        private const string Source = "BattleSystem.ImpactRules";

        /// <summary>Ошибка нарушения контракта. Исключений не бросает: вызывающий сам прекращает операцию.</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);

        /// <summary>Предупреждение: операция выполнена, но, вероятно, не так, как ждали.</summary>
        /// <param name="message">Текст предупреждения</param>
        internal static void Warning(string message) => Log.Print(LogLevel.Warning, message, Source);
    }
}
