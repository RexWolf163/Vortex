using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.Actions;

namespace Vortex.Core.NetworkSystem.Model
{
    /// <summary>
    /// Реестр активных запросов: все запущенные и не забранные запросы, очередь ожидающих слот,
    /// число выполняющихся; события «добавлен» и «удалён».
    /// </summary>
    /// <remarks>
    /// Модель только хранит: состав, очередь и счётчик меняет контроллер, он же проверяет лимит и вызывает
    /// события.
    /// </remarks>
    public sealed class QueryRegistry
    {
        private readonly List<Query> _queries = new();
        private readonly List<Query> _queue = new();

        /// <summary>Запрос добавлен в реестр.</summary>
        public event Action<Query> OnAdded;

        /// <summary>Запрос удалён из реестра.</summary>
        public event Action<Query> OnRemoved;

        /// <summary>Запросы реестра в порядке номеров.</summary>
        public IReadOnlyList<Query> Queries => _queries;

        /// <summary>Запросы, ожидающие слот, в порядке постановки в очередь.</summary>
        public IReadOnlyList<Query> Queue => _queue;

        /// <summary>Число выполняющихся запросов.</summary>
        public int RunningCount { get; internal set; }

        /// <summary>Создать пустой реестр.</summary>
        internal QueryRegistry()
        {
        }

        /// <summary>Вставить запрос в список на указанное место. Место по номеру запроса считает контроллер.</summary>
        internal void Insert(int index, Query query) => _queries.Insert(index, query);

        /// <summary>Убрать запрос из списка.</summary>
        internal void RemoveFromList(Query query) => _queries.Remove(query);

        /// <summary>Поставить запрос в конец очереди ожидающих слот.</summary>
        internal void AddToQueue(Query query) => _queue.Add(query);

        /// <summary>Убрать запрос из очереди ожидающих слот.</summary>
        internal void RemoveFromQueue(Query query) => _queue.Remove(query);

        /// <summary>
        /// Очистить список и очередь, обнулить число выполняющихся. Событие «удалён» не вызывает: по каждому
        /// запросу его объявляет контроллер.
        /// </summary>
        internal void Clear()
        {
            _queries.Clear();
            _queue.Clear();
            RunningCount = 0;
        }

        /// <summary>Объявить, что запрос добавлен. Зовёт контроллер после вставки в список.</summary>
        internal void CallOnAdded(Query query) => OnAdded.Fire(query);

        /// <summary>Объявить, что запрос удалён. Зовёт контроллер после удаления из списка.</summary>
        internal void CallOnRemoved(Query query) => OnRemoved.Fire(query);
    }
}
