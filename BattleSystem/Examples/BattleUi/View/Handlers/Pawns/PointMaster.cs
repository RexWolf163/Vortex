using System;
using UnityEngine;
using Vortex.Core.System.Abstractions;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Точка-хозяин: где должна стоять ведомая пешка (<see cref="PointSlave"/>). Только источник позиции — сам ничего
    /// не хранит и никого не двигает. Ставится на слот стороны; слот может жить в раскладке (HorizontalLayout) —
    /// пешка следует за его текущей позицией.
    /// Выставление пешки в слот — ссылка на хозяина слота в <c>DataStorage</c> пешки
    /// </summary>
    public class PointMaster : MonoBehaviour, IDataStorage
    {
        /// <summary>
        /// Мировая позиция точки
        /// </summary>
        public Vector3 Position => transform.position;

        public event Action OnUpdateLink;

        public T GetData<T>() where T : class
        {
            if (typeof(T) == typeof(PointMaster))
                return (T)(object)this;
            return default;
        }
    }
}