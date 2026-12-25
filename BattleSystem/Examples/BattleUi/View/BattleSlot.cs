using System;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Слот стороны поля: где стоит пешка и точки атаки, связанные с этим слотом
    /// </summary>
    [Serializable]
    public class BattleSlot
    {
        /// <summary>
        /// Где стоит пешка слота: на нём <see cref="PointMaster"/>, за которым следует пешка из общего слоя
        /// </summary>
        [SerializeField, HorizontalGroup, LabelWidth(40)]
        private Transform slot;

        /// <summary>
        /// Точка начала атаки для пешки этого слота
        /// </summary>
        [SerializeField, HorizontalGroup, LabelWidth(40)]
        private Transform start;

        /// <summary>
        /// Точка «перед позицией»: сюда приходит атакующий, когда пешка этого слота — цель
        /// </summary>
        [SerializeField, HorizontalGroup, LabelWidth(40)]
        private Transform target;

        [NonSerialized] private PointMaster _master;

        public Transform Slot => slot;

        public Transform Start => start;

        public Transform Target => target;

        /// <summary>
        /// Хозяин позиции пешки слота (<see cref="PointMaster"/> на <see cref="Slot"/>). Fail-fast: нет — исключение
        /// </summary>
        public PointMaster Master
        {
            get
            {
                if (_master == null)
                    _master = slot.GetComponent<PointMaster>();
                if (_master == null)
                    throw new NullReferenceException($"[BattleSlot] На слоте {slot.name} нет {nameof(PointMaster)}");
                return _master;
            }
        }
    }
}
