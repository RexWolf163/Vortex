using System;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.Core.ResourceSyncSystem
{
    /// <summary>
    /// Каналы сообщений ядра пакета: fast-fail (записать сообщение исключения в лог как ошибку и вернуть то же
    /// исключение, чтобы вызывающий бросил его сам — <c>throw ResourceSyncTools.Fail(...)</c>) и безопасная запись
    /// в лог для побочных путей.
    /// </summary>
    /// <remarks>
    /// Канал сообщения ядра — <see cref="Log"/>; в Unity-слое пакета fast-fail идёт через <c>Debug.LogError</c>.
    /// Правило пакета: на чужих стеках (рассылки готовности, очередь готовности кэша, выдача итога, прогон запуска)
    /// лог пишется только через <see cref="SafeLog"/> — сбой самого лога не срывает следующий шаг. Fast-fail
    /// (<see cref="Fail"/>) остаётся исключением вызывающему.
    /// </remarks>
    internal static class ResourceSyncTools
    {
        /// <summary>
        /// Записать в лог; сбой самого лога (например, драйвер лога ещё не подключён) наружу не выходит.
        /// </summary>
        internal static void SafeLog(LogLevel level, string text, string source)
        {
            try
            {
                Log.Print(level, text, source);
            }
            catch
            {
                // Лог недоступен — писать некуда
            }
        }

        /// <summary>Записать сообщение исключения в лог как ошибку и вернуть исключение для <c>throw</c>.</summary>
        /// <param name="exception">Исключение с читаемым сообщением.</param>
        /// <param name="source">Имя типа, сообщающего об ошибке.</param>
        internal static Exception Fail(Exception exception, string source)
        {
            Log.Print(LogLevel.Error, exception.Message, source);
            return exception;
        }
    }
}
