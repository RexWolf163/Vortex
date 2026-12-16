using System;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.Choreography.Links
{
    /// <summary>
    /// Ссылка потребителя на источник по букве ТЗ 2.11: прямое поле и запасное <see cref="IDataStorage"/>.
    /// Статический <see cref="Resolve{T}"/> — разовое разрешение (явные проверки Unity-null); экземпляр — подписка
    /// на шину хореографа (<see cref="IChoreographer.OnEvent"/>) с перепривязкой по
    /// <see cref="IDataSource.OnUpdateLink"/> хранилища.
    /// </summary>
    /// <remarks>
    /// Прямое поле задано — хранилище не используется. Перепривязка: отписка от прежнего источника и обнуление
    /// кэша, затем новое разрешение и подписка. <see cref="Close"/> обнуляет кэш источника — повторный
    /// <see cref="Open"/> подписывается заново.
    /// </remarks>
    internal sealed class ChoreographySourceLink
    {
        private readonly Action<string> _onEvent;
        private Object _direct;
        private MonoBehaviour _storage;
        private IChoreographer _source;

        /// <summary>Подписка на шину источника.</summary>
        /// <param name="onEvent">Обработчик события шины.</param>
        internal ChoreographySourceLink(Action<string> onEvent) => _onEvent = onEvent;

        /// <summary>Подписан на шину найденного хореографа.</summary>
        internal bool IsSubscribed => _source != null;

        /// <summary>
        /// Источник: прямое поле, если задано (Unity-null — не задано), иначе <c>GetData&lt;T&gt;()</c> хранилища;
        /// ни того ни другого — <c>null</c>.
        /// </summary>
        /// <param name="direct">Прямая ссылка.</param>
        /// <param name="storage">Запасное хранилище (<see cref="IDataStorage"/>).</param>
        internal static T Resolve<T>(Object direct, MonoBehaviour storage) where T : class =>
            direct != null ? direct as T
            : storage != null ? ((IDataStorage)storage).GetData<T>()
            : null;

        /// <summary>
        /// Подписаться на шину хореографа; через хранилище — ещё и на его перепривязку. Прежняя подписка снимается.
        /// </summary>
        /// <param name="direct">Прямая ссылка на хореографа.</param>
        /// <param name="storage">Запасное хранилище.</param>
        internal void Open(Object direct, MonoBehaviour storage)
        {
            Close();
            _direct = direct;
            if (direct == null && storage != null)
            {
                _storage = storage;
                ((IDataStorage)storage).OnUpdateLink += Relink;
            }

            Attach();
        }

        /// <summary>Снять подписку на шину и на перепривязку; кэш источника обнуляется.</summary>
        internal void Close()
        {
            Detach();
            if (_storage != null)
                ((IDataStorage)_storage).OnUpdateLink -= Relink;
            _storage = null;
            _direct = null;
        }

        private void Relink()
        {
            Detach();
            Attach();
        }

        private void Attach()
        {
            _source = Resolve<IChoreographer>(_direct, _storage);
            if (_source != null)
                _source.OnEvent += _onEvent;
        }

        private void Detach()
        {
            if (_source != null)
                _source.OnEvent -= _onEvent;
            _source = null;
        }
    }
}
