using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Настройки масштаба по высоте на поле боя (<see cref="PawnScaleHandler"/>): масштаб внизу и вверху области
    /// выравнивания и сама область. Один ассет подключается во все хэндлеры, которые должны масштабироваться одинаково —
    /// пешки и эффекты на них
    /// </summary>
    [CreateAssetMenu(menuName = "BattleGame/Pawn Scale Settings")]
    public class PawnScaleSettings : ScriptableObject
    {
        [SerializeField, Tooltip("Масштаб в нижней точке области.")]
        private float bottomScale = 1f;

        [SerializeField, Tooltip("Масштаб в верхней точке области.")]
        private float topScale = 1f;

        [SerializeField, Tooltip("Область выравнивания: по её низу и верху считаются крайние масштабы.")]
        private PawnScaleHandler.Area area = PawnScaleHandler.Area.RootCanvas;

        /// <summary>Масштаб в нижней точке области</summary>
        public float BottomScale => bottomScale;

        /// <summary>Масштаб в верхней точке области</summary>
        public float TopScale => topScale;

        /// <summary>Область выравнивания</summary>
        public PawnScaleHandler.Area Area => area;
    }
}
