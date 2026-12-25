using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.AI
{
    /// <summary>Служебные операции пакета: сообщения в лог Vortex и перевод боя в «Отказ».</summary>
    internal static class AiTools
    {
        private const string Source = "BattleSystem.Examples.AI";

        /// <summary>Обычная запись: что решил ИИ</summary>
        /// <param name="message">Текст</param>
        internal static void Info(string message) => Log.Print(LogLevel.Common, message, Source);

        /// <summary>Ошибка. Исключений не бросает: вызывающий сам решает, прекращать ли операцию</summary>
        /// <param name="message">Текст ошибки</param>
        internal static void Error(string message) => Log.Print(LogLevel.Error, message, Source);

        /// <summary>
        /// Увести бой в «Отказ» из-за исключения на кадре. Бой уже не в «бою» или отклонил перевод — ошибка в лог:
        /// иначе исключение асинхронного шага потерялось бы
        /// </summary>
        /// <param name="text">Что делал ИИ</param>
        /// <param name="exception">Исключение</param>
        internal static void Fault(string text, Exception exception)
        {
            if (BattleBus.Data.State == BattleState.Battle && BattleBus.Fault(text, exception))
                return;
            Error($"{text} Бой в «{BattleBus.Data.State}». {exception}");
        }
    }
}
