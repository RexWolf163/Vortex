using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Операции реестра активных запросов без решений: добавить запрос на место по номеру, убрать,
    /// поставить в очередь, убрать из очереди, занять и освободить слот.
    /// </summary>
    /// <remarks>
    /// Когда вызывать операцию, кому дать слот и не превышен ли лимит — решает главный контроллер.
    /// Состояние запроса здесь не меняется, события реестра не вызываются: «добавлен» и «удалён» объявляет
    /// главный контроллер, когда переход запроса записан целиком.
    /// </remarks>
    internal static class QueryRegistryController
    {
        /// <summary>
        /// Добавить запрос в список на место по номеру. Запрос, созданный раньше, но запущенный позже,
        /// встаёт перед запросами с большим номером.
        /// </summary>
        internal static void Add(this QueryRegistry registry, Query query)
        {
            var queries = registry.Queries;
            var index = queries.Count;
            while (index > 0 && queries[index - 1].Id > query.Id)
                index--;
            registry.Insert(index, query);
        }

        /// <summary>Убрать запрос из списка.</summary>
        internal static void Remove(this QueryRegistry registry, Query query) => registry.RemoveFromList(query);

        /// <summary>Поставить запрос в конец очереди ожидающих слот.</summary>
        internal static void Enqueue(this QueryRegistry registry, Query query) => registry.AddToQueue(query);

        /// <summary>Убрать запрос из очереди ожидающих слот: слот получен или запрос завершён.</summary>
        internal static void Dequeue(this QueryRegistry registry, Query query) => registry.RemoveFromQueue(query);

        /// <summary>Занять слот: выполняющихся стало на один больше.</summary>
        internal static void TakeSlot(this QueryRegistry registry) => registry.RunningCount++;

        /// <summary>Освободить слот: выполняющихся стало на один меньше.</summary>
        internal static void FreeSlot(this QueryRegistry registry) => registry.RunningCount--;
    }
}
