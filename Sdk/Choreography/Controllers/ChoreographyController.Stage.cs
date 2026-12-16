using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.Sdk.Choreography.Controllers
{
    /// <summary>
    /// Запись признака «этап оси завершён»: фабрика с запиранием ключом владельца, сброс при входе в точку
    /// и завершение этапа.
    /// </summary>
    /// <remarks>
    /// Обычные статические методы, не расширения: расширение на <see cref="BoolData"/> открылось бы любому
    /// реактиву сборки. Ключ — тот же <see cref="Key"/>, второго ключа нет.
    /// </remarks>
    internal static partial class ChoreographyController
    {
        /// <summary>
        /// Создаёт признак завершения этапа (<c>false</c>) и сразу запирает его ключом — до выдачи ссылки.
        /// Вызывается один раз за жизнь оси.
        /// </summary>
        internal static BoolData CreateStageComplete()
        {
            var flag = new BoolData(false);
            flag.SetOwner(Key);
            return flag;
        }

        /// <summary>Этап не завершён — вход оси в точку.</summary>
        /// <param name="flag">Признак завершения этапа оси.</param>
        internal static void ResetStage(BoolData flag) => flag.Set(false, Key);

        /// <summary>Этап завершён.</summary>
        /// <param name="flag">Признак завершения этапа оси.</param>
        internal static void CompleteStage(BoolData flag) => flag.Set(true, Key);
    }
}
