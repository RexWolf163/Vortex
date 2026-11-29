using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.System.Abstractions;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Системный контроллер сети и точка входа пакета: слот сетевого драйвера, выдача нового запроса,
    /// регистрация источников токена, реестр активных запросов на чтение, выключатель сети, политика повторов
    /// по умолчанию, простые методы.
    /// </summary>
    /// <remarks>
    /// Создать запрос и зарегистрировать источник токена можно до подключения драйвера. Запуск запроса,
    /// политика повторов по умолчанию и простые методы требуют подключённого драйвера и готовых настроек.
    /// Запрос собирается цепочкой и запускается операциями над запросом.
    /// </remarks>
    public partial class Network : SystemController<Network, INetworkDriver>
    {
        /// <summary>Ключ владельца наблюдаемых полей запросов: менять их может только этот контроллер.</summary>
        private static readonly object Key = new();

        /// <summary>Номер последнего созданного запроса.</summary>
        private static int _lastQueryId;

        /// <summary>
        /// Реестр активных запросов: запущенные и ещё не забранные. Только чтение и события «добавлен»,
        /// «удалён»; один объект на всё время работы.
        /// </summary>
        public static QueryRegistry Registry { get; } = new();

        /// <summary>
        /// Выключатель сети. Пока сеть выключена, запускаемые запросы завершаются без обращения к сети с итогом
        /// <see cref="QueryOutcome.NetworkDisabled"/>. По умолчанию сеть включена.
        /// </summary>
        public static bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Политика повторов по умолчанию из настроек связи. От неё собирают политику отдельного запроса
        /// её методами замены значений.
        /// </summary>
        public static RetryPolicy DefaultRetryPolicy => NetworkSettings.DefaultRetryPolicy;

        /// <summary>
        /// Новый запрос с заданным методом: следующий номер, наблюдаемые поля заперты ключом контроллера,
        /// состояние — <see cref="QueryState.Building"/>.
        /// </summary>
        public static Query Create(QueryMethod method)
        {
            var query = new Query(++_lastQueryId);
            query.SetOwner(Key);
            query.Method = method;
            return query;
        }
    }
}
