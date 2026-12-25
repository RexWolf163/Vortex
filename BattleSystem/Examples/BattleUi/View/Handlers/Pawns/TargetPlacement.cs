using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Правило размещения точки цели эффектов (<see cref="PawnTargetPointSource"/>): сдвиг от точки цели, выбираемый
    /// заново при каждом размещении. Единицы — единицы канвы; ось X — «вперёд» для пешки игрока (у пешки противника
    /// зеркалится источником), Y — вверх
    /// </summary>
    public interface ITargetPlacement
    {
        /// <summary>Выбрать сдвиг от точки цели, единицы канвы</summary>
        Vector2 Roll();
    }

    /// <summary>
    /// Случайная точка в эллипсе: центр — точка цели плюс вектор смещения <see cref="Offset"/>, полуоси —
    /// <see cref="Radius"/> (по X и Y отдельно: пол в перспективе — сплюснутый круг). Точка распределена по площади
    /// эллипса равномерно. Нулевые полуоси — ровно в центре
    /// </summary>
    [Serializable]
    public sealed class EllipsePlacement : ITargetPlacement
    {
        [SerializeField, Tooltip("Смещение центра эллипса от точки цели, единицы канвы. X — вперёд для пешки игрока.")]
        private Vector2 offset;

        [SerializeField, Tooltip("Полуоси эллипса по X и Y, единицы канвы. 0 — без разброса.")]
        private Vector2 radius;

        public EllipsePlacement()
        {
        }

        public EllipsePlacement(Vector2 offset, Vector2 radius)
        {
            this.offset = offset;
            this.radius = new Vector2(Mathf.Max(0f, radius.x), Mathf.Max(0f, radius.y));
        }

        /// <summary>Смещение центра эллипса от точки цели, единицы канвы</summary>
        public Vector2 Offset => offset;

        /// <summary>Полуоси эллипса, единицы канвы</summary>
        public Vector2 Radius => radius;

        public Vector2 Roll()
        {
            var angle = Random.value * Mathf.PI * 2f;
            // Корень доли радиуса — равномерно по площади, а не скученно у центра
            var share = Mathf.Sqrt(Random.value);
            return offset + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y) * share;
        }
    }
}
