using UnityEngine;
using Vortex.Unity.Extensions.Abstractions;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Область выравнивания масштаба пешек (<see cref="PawnScaleHandler"/> в режиме
    /// <see cref="PawnScaleHandler.Area.ScaleTarget"/>): низ и верх её RectTransform — точки нижнего и верхнего масштаба.
    /// Синглтон: на сцене (или в открытом префабе) один
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PawnScaleTarget : MonoBehaviourSingleton<PawnScaleTarget>
    {
        /// <summary>
        /// RectTransform области; области нет — <c>null</c>
        /// </summary>
        public static RectTransform Rect => Instance != null ? (RectTransform)Instance.transform : null;
    }
}
