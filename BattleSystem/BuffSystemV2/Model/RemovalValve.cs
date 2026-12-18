using Vortex.BattleSystem.CoreV2.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Состояние клапана снятия экземпляра баффа: открыт ли и кто открыл. <c>default</c> — закрыт. Правило «первый
    /// запросивший открывает, повторные запросы без эффекта, закрыть нельзя» исполняют правила баффов; снятие —
    /// в конце того же вызова капсулы. Вне вызова клапан всегда закрыт, поэтому не сохраняется (отклонение О-13).
    /// </summary>
    public readonly struct RemovalValve
    {
        private RemovalValve(LogicAuthor author)
        {
            IsOpen = true;
            Author = author;
        }

        /// <summary>Закрытый клапан</summary>
        public static readonly RemovalValve Closed = default;

        /// <summary>Клапан открыт — снятие запрошено</summary>
        public bool IsOpen { get; }

        /// <summary>Автор открытия; <see cref="LogicAuthor.None"/> — открыли правила баффов (сила упала до 0)</summary>
        public LogicAuthor Author { get; }

        /// <summary>Открытый клапан с автором</summary>
        public static RemovalValve Open(LogicAuthor author) => new(author);
    }
}
