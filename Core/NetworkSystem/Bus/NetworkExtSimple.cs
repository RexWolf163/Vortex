using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>
    /// Простые методы: запрос одной строкой к хосту из настроек связи. Метод запроса берётся из настроек.
    /// Объект и набор параметров отправляются методами с разными именами: набор не того типа
    /// не подменит собой объект.
    /// </summary>
    public partial class Network
    {
        /// <summary>Отправить объект без результата: запрос освобождается сам по завершении.</summary>
        public static void Send(string hostName, string path, object data) =>
            Launch(CreateSimple(hostName, path).SetObject(data).SetAutoRelease(true));

        /// <summary>
        /// Отправить набор параметров без результата: запрос освобождается сам по завершении.
        /// У GET и HEAD параметры идут в адрес, у остальных методов — телом-формой.
        /// </summary>
        public static void SendParameters(string hostName, string path,
            IEnumerable<KeyValuePair<string, object>> parameters) =>
            Launch(SetSimpleParameters(CreateSimple(hostName, path), parameters).SetAutoRelease(true));

        /// <summary>Отправить объект и дождаться завершения: запрос освобождается и возвращается.</summary>
        public static UniTask<Query> SendAsync(string hostName, string path, object data) =>
            RunAndRelease(CreateSimple(hostName, path).SetObject(data));

        /// <summary>
        /// Отправить набор параметров и дождаться завершения: запрос освобождается и возвращается.
        /// У GET и HEAD параметры идут в адрес, у остальных методов — телом-формой.
        /// </summary>
        public static UniTask<Query> SendParametersAsync(string hostName, string path,
            IEnumerable<KeyValuePair<string, object>> parameters) =>
            RunAndRelease(SetSimpleParameters(CreateSimple(hostName, path), parameters));

        /// <summary>Запрос простого метода: метод из настроек связи, хост по имени, путь.</summary>
        private static Query CreateSimple(string hostName, string path) =>
            Create(NetworkSettings.SimpleMethod).SetHost(hostName).SetPath(path);

        /// <summary>Набор параметров простого метода: в адрес у GET и HEAD, телом-формой у остальных.</summary>
        private static Query SetSimpleParameters(Query query, IEnumerable<KeyValuePair<string, object>> parameters) =>
            query.Method == QueryMethod.Get || query.Method == QueryMethod.Head
                ? query.SetParameters(parameters)
                : query.SetForm(parameters);

        /// <summary>Запустить запрос, дождаться завершения, освободить и вернуть его.</summary>
        private static async UniTask<Query> RunAndRelease(Query query)
        {
            Launch(query);
            await WaitAsync(query);
            Release(query);
            return query;
        }
    }
}
