using System;
using UnityEngine;

namespace Vortex.Unity.NetworkSystem.Attributes
{
    /// <summary>
    /// Помечает string-поле как имя хоста из настроек связи. В инспекторе поле заменяется выпадающим списком
    /// имён из общего списка хостов: внутри ассета настроек — из этого ассета, в остальных местах — из всех
    /// ассетов настроек связи проекта. Адрес по имени ядро берёт из активного окружения при запуске запроса.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class HostFieldAttribute : PropertyAttribute
    {
    }
}
