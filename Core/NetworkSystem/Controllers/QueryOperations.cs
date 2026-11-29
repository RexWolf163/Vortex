using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Bus;
using Vortex.Core.NetworkSystem.Model;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Операции потребителя над запросом: запустить, дождаться, забрать результат, освободить, прочитать тело
    /// в объект. Каждая — одно обращение к контроллеру сети <see cref="Network"/>.
    /// </summary>
    public static class QueryOperations
    {
        /// <summary>
        /// Запустить запрос. Допустимо один раз, пока запрос собирается; после запуска параметры запроса
        /// неизменны.
        /// </summary>
        public static Query Send(this Query query)
        {
            Network.Launch(query);
            return query;
        }

        /// <summary>
        /// Дождаться завершения запущенного запроса. Отмена, таймаут и ошибки — итог запроса, не исключение.
        /// </summary>
        public static UniTask<Query> WaitAsync(this Query query) => Network.WaitAsync(query);

        /// <summary>
        /// Забрать запрос с присвоенным итогом: он исключается из реестра и остаётся у вызывающего. Доступно
        /// один раз, не для запроса с автоосвобождением и не после «освободить». Из обработчика завершения
        /// запрос возвращается сразу, а реестр покидает после рассылки оповещений.
        /// </summary>
        public static Query GetResult(this Query query) => Network.Take(query);

        /// <summary>
        /// Освободить запрос, результат которого не нужен. Для незавершённого запроса это запрос на отмену:
        /// итог «отменён» и освобождение наступают на ближайшем кадре, не внутри вызова.
        /// На уже освобождённом запросе ничего не делает; незапущенный запрос освобождать нельзя.
        /// </summary>
        public static void Release(this Query query) => Network.Release(query);

        /// <summary>
        /// Прочитать тело ответа в объект класса <typeparamref name="T"/>. Доступно после завершения запроса
        /// и не для запроса с файлом-приёмником; исход чтения — в результате, не исключением.
        /// </summary>
        public static ReadResult<T> Read<T>(this Query query) => Network.Read<T>(query);
    }
}
