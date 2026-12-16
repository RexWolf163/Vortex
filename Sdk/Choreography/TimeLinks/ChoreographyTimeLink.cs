using System;
using UnityEngine;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.TimeLinks
{
    /// <summary>
    /// Абстрактный элемент состояния оси: роль связи с каналом времени точки (сеттер, чтец, болванка),
    /// тип соседнего элемента того же состояния (у болванки соседа нет) и ось-хозяин.
    /// Наследник из другой сборки переопределяет члены как <c>protected override</c>
    /// и ставит свой <c>[Serializable]</c>.
    /// </summary>
    /// <remarks>
    /// Контракт сеттера: время объявляется синхронно в своём <c>Set</c> через <see cref="DeclareTime"/> — позже
    /// (в следующих кадрах, из колбэков) объявлять нельзя. Хореограф держит максимум объявлений этапа и публикует его в
    /// канал после входа всех осей; вне прогона объявления игнорирует.
    /// Чтец подписывается на канал (<see cref="TimeChannel"/>) в своём <c>Set</c> и отписывается в <c>DefaultState</c>;
    /// в канал время приходит после входа всех осей, поэтому порядок осей и элементов состояния не важен.
    /// Очистку канала при открытии этапа (<see cref="ChoreographyTime.NotDeclared"/>) чтец пропускает.
    /// Хозяина проставляет кнопка «Настроить свитчер» оси; соответствие роли и типа соседа проверяет самопроверка
    /// хореографа.
    /// </remarks>
    [Serializable]
    public abstract class ChoreographyTimeLink : StateItem
    {
        [SerializeField, Tooltip("Ось-хозяин: её свитчер содержит состояние с этим элементом.")]
        private ChoreographyAxis owner;

        /// <summary>
        /// Роль элемента.
        /// </summary>
        protected internal abstract ChoreographyTimeLinkRole Role { get; }

        /// <summary>
        /// Тип соседнего элемента того же состояния; null — только у <see cref="ChoreographyTimeLinkRole.Dummy"/>.
        /// </summary>
        protected internal abstract Type NeighborType { get; }

        /// <summary>Ось-хозяин.</summary>
        protected internal ChoreographyAxis Owner => owner;

        /// <summary>
        /// Канал времени точки хореографа оси-хозяина — для чтеца; <c>null</c> — нет хозяина или хореограф не подключён
        /// (вне Play Mode).
        /// </summary>
        protected IChoreographyTimeChannel TimeChannel => owner != null ? owner.TimeChannel : null;

        /// <summary>
        /// Объявить время текущего состояния оси-хозяина (сеттер, синхронно из своего <c>Set</c>).
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        protected void DeclareTime(float seconds)
        {
            if (owner == null)
            {
                Log.Print(LogLevel.Error, $"[Choreography] {GetType().Name}: ось-хозяин не задана — время не объявлено.",
                    null);
                return;
            }

            owner.DeclareTime(seconds);
        }

        /// <summary>
        /// Сосед — единственный элемент типа <see cref="NeighborType"/> в своём состоянии свитчера оси-хозяина
        /// (состояние ищется по ссылке на этот элемент). Не найден, найден не один или нет хозяина — ошибка в лог,
        /// <c>null</c>.
        /// </summary>
        protected StateItem FindNeighbor()
        {
            if (owner == null || NeighborType == null)
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] {GetType().Name}: ось-хозяин или тип соседа не задан — сосед не найден.", owner);
                return null;
            }

            foreach (var state in owner.Switcher.States)
            {
                if (!Contains(state.StateItems, this))
                    continue;

                StateItem neighbor = null;
                var count = 0;
                foreach (var item in state.StateItems)
                {
                    if (ReferenceEquals(item, this) || !NeighborType.IsInstanceOfType(item))
                        continue;
                    neighbor = item;
                    count++;
                }

                if (count == 1)
                    return neighbor;

                Log.Print(LogLevel.Error,
                    $"[Choreography] ось «{owner.name}», состояние «{state.Name}»: соседей типа " +
                    $"{NeighborType.Name} — {count}, нужен ровно один.", owner);
                return null;
            }

            Log.Print(LogLevel.Error,
                $"[Choreography] ось «{owner.name}»: {GetType().Name} не найден в состояниях её свитчера.", owner);
            return null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Для <c>Clone()</c> наследника: копии — того же хозяина (копия состояния живёт в том же свитчере).
        /// </summary>
        /// <param name="clone">Новый экземпляр наследника.</param>
        protected TLink WithOwner<TLink>(TLink clone) where TLink : ChoreographyTimeLink
        {
            clone.owner = owner;
            return clone;
        }
#endif

        /// <summary>Элемент есть в списке — сравнение по ссылке.</summary>
        private static bool Contains(StateItem[] items, StateItem item)
        {
            foreach (var candidate in items)
                if (ReferenceEquals(candidate, item))
                    return true;
            return false;
        }
    }
}
