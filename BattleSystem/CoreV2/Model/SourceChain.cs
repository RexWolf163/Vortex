using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Неизменяемый путь авторов, породивших кадры от корня действия до текущего кадра. Добавление автора даёт новую
    /// цепочку с общим префиксом — дочерний кадр получает свою копию, соседние ветки друг друга не видят.
    /// <c>default</c> — пустая цепочка (корень действия). Решение «логику из цепочки не вызывать» принимает расчёт
    /// действия, здесь — только запрос «автор на пути». Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Одобренное отклонение О-7: проверка «автор на пути» — цикл по собственной неизменяемой коллекции.
    /// </remarks>
    public readonly struct SourceChain
    {
        private readonly SourceChainNode _last;

        private SourceChain(SourceChainNode last) => _last = last;

        /// <summary>Пустая цепочка — корень действия</summary>
        public static readonly SourceChain Empty = default;

        /// <summary>Цепочка пуста</summary>
        public bool IsEmpty => _last == null;

        /// <summary>Число авторов на пути</summary>
        public int Count => _last?.Depth ?? 0;

        /// <summary>
        /// Новая цепочка: этот путь и автор в конце
        /// </summary>
        /// <exception cref="ArgumentException">Автор — «без автора»</exception>
        public SourceChain With(LogicAuthor author)
        {
            if (author.IsNone)
                throw new ArgumentException("В цепочку источников нельзя добавить «без автора».", nameof(author));
            return new SourceChain(new SourceChainNode(author, _last));
        }

        /// <summary>Автор есть на пути</summary>
        public bool Contains(LogicAuthor author)
        {
            for (var node = _last; node != null; node = node.Parent)
                if (node.Author.Equals(author))
                    return true;
            return false;
        }

        /// <summary>
        /// На пути есть автор с этим id слота — у любого носителя логики (сверка «пресет + слот» для логик применения:
        /// id слота стабилен и уникален в пресете, у нового экземпляра новый id носителя, О-61). Сравнение порядковое
        /// </summary>
        /// <param name="slotId">Id слота</param>
        /// <remarks>
        /// Ложное совпадение возможно, если id слотов разных пресетов совпали (клонированные при импорте v1): логика
        /// тогда не вызывается — консервативно (О-96). Решения «не вызывать» здесь нет — его принимает расчёт действия.
        /// </remarks>
        public bool ContainsSlot(string slotId)
        {
            for (var node = _last; node != null; node = node.Parent)
                if (string.Equals(node.Author.SlotId, slotId, StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>
        /// Авторы пути от корня к концу — в начало буфера
        /// </summary>
        /// <param name="buffer">Буфер не короче <see cref="Count"/></param>
        /// <exception cref="ArgumentException">Буфер короче цепочки</exception>
        public void CopyTo(LogicAuthor[] buffer)
        {
            if (buffer == null || buffer.Length < Count)
                throw new ArgumentException("Буфер короче цепочки источников.", nameof(buffer));
            for (var node = _last; node != null; node = node.Parent)
                buffer[node.Depth - 1] = node.Author;
        }
    }

    /// <summary>
    /// Узел цепочки источников: автор, ссылка на предыдущий узел и глубина. Неизменяем; разделяется дочерними цепочками.
    /// </summary>
    internal sealed class SourceChainNode
    {
        internal SourceChainNode(LogicAuthor author, SourceChainNode parent)
        {
            Author = author;
            Parent = parent;
            Depth = parent == null ? 1 : parent.Depth + 1;
        }

        /// <summary>Автор узла</summary>
        internal LogicAuthor Author { get; }

        /// <summary>Предыдущий узел; у первого — null</summary>
        internal SourceChainNode Parent { get; }

        /// <summary>Номер узла от корня, с 1</summary>
        internal int Depth { get; }
    }
}
