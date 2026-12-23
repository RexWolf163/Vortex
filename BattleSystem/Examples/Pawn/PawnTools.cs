using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.Pawn
{
    /// <summary>
    /// Служебные операции пакета Pawn: сообщения в лог Vortex и единый формат сообщения об отказе пешки —
    /// «{вход} пешки {имя}: {причина}.»; пустое имя — «(без имени)».
    /// </summary>
    internal static class PawnTools
    {
        /// <summary>Вход рождения в сообщениях</summary>
        internal const string BirthEntry = "Рождение";

        /// <summary>Вход загрузки в сообщениях</summary>
        internal const string LoadEntry = "Загрузка";

        /// <summary>Снятие состояния в сообщениях</summary>
        internal const string SnapshotEntry = "Снятие состояния";

        /// <summary>Пересчёт положения в сообщениях</summary>
        internal const string RecalculationEntry = "Пересчёт положения";

        private const string Source = "BattleSystem.Examples.Pawn";
        private const string NoName = "(без имени)";

        /// <summary>Ошибка операции над пешкой в едином формате. Исключений не бросает.</summary>
        /// <param name="entry">Вход или операция</param>
        /// <param name="id">Имя пешки; пустое — «(без имени)»</param>
        /// <param name="problem">Причина</param>
        internal static void Error(string entry, string id, string problem) => Error(Format(entry, id, problem));

        /// <summary>Предупреждение операции над пешкой в едином формате.</summary>
        /// <param name="entry">Вход или операция</param>
        /// <param name="id">Имя пешки; пустое — «(без имени)»</param>
        /// <param name="problem">Что случилось</param>
        internal static void Warning(string entry, string id, string problem) => Warning(Format(entry, id, problem));

        private static void Error(string message) => Log.Print(LogLevel.Error, message, Source);

        private static void Warning(string message) => Log.Print(LogLevel.Warning, message, Source);

        private static string Format(string entry, string id, string problem) =>
            $"{entry} пешки {(string.IsNullOrEmpty(id) ? NoName : id)}: {problem}.";
    }
}
