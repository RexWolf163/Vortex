using System;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Точка движения — позиция своего <see cref="Transform"/> в мировых координатах. Хранилище одной точки:
    /// <see cref="GetData{T}"/> отдаёт себя по типу <see cref="IMoveTarget"/>.
    /// </summary>
    public class TransformPointSource : MonoBehaviour, IMoveTarget, IDataStorage
    {
        /// <inheritdoc />
        public Vector3 WorldPosition => transform.position;

        /// <summary>Ссылка не пересоздаётся — событие не поднимается.</summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <summary>Отдаёт себя по типу <see cref="IMoveTarget"/>; другие типы — <c>null</c>.</summary>
        public T GetData<T>() where T : class => typeof(T) == typeof(IMoveTarget) ? this as T : null;
    }
}
