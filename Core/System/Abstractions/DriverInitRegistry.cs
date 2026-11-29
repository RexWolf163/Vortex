using System;
using System.Collections.Generic;
using Vortex.Core.System.Enums;

namespace Vortex.Core.System.Abstractions
{
    /// <summary>
    /// Отметки подключения драйверов по системам: запускалось ли подключение и завершилось ли оно без исключения.
    /// </summary>
    /// <remarks>
    /// Пишет только <see cref="SystemController{T,TD}.SetDriver"/>: отметка «запущено» ставится, когда драйвер
    /// прошёл белый список, и снимается после возврата из его <c>Init()</c>. Исключение подключения или
    /// инициализации — в том числе обработчика готовности, вызванного внутри <c>Init()</c>, — оставляет отметку
    /// «запущено». Отметки живут до перезагрузки домена. Контракт драйверов не меняется.
    /// </remarks>
    public static class DriverInitRegistry
    {
        private static readonly Dictionary<Type, DriverInitState> States = new();

        /// <summary>Состояние подключения драйвера системы.</summary>
        /// <param name="systemType">Тип системы (контроллера).</param>
        public static DriverInitState GetState(Type systemType) =>
            States.TryGetValue(systemType, out var state) ? state : DriverInitState.NotStarted;

        internal static void MarkStarted(Type systemType) => States[systemType] = DriverInitState.Started;

        internal static void MarkCompleted(Type systemType) => States[systemType] = DriverInitState.Completed;
    }
}
