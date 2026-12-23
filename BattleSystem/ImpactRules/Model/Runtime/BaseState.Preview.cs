using UnityEngine;

namespace Vortex.BattleSystem.ImpactRules.Model.Runtime
{
    /// <summary>
    /// Учёт расчёта для пробы: идущая проба и число боевых корней, не прошедших делегат. Писатель — контроллер пробы.
    /// Сбрасывается на старте сессии и при снятии сбоя ImpactWave: делегаты сорванных корней уже не придут.
    /// </summary>
    internal static partial class BaseState
    {
        /// <summary>
        /// Идущая проба; null — пробы нет. Отменённая остаётся идущей, пока её корни не прошли делегат
        /// </summary>
        internal static BattleAction PreviewAction { get; set; }

        /// <summary>Боевые корни, поставленные и ещё не прошедшие делегат</summary>
        internal static int LiveRoots { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPreviewOnSessionStart()
        {
            PreviewAction = null;
            LiveRoots = 0;
        }
    }
}
