using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Публикация списка полей пешки для ImpactWave: в пределах кадра списки участника неизменны, поэтому изменение
    /// изнутри кадра (идёт логика) откладывается до делегата текущего корня, вне кадра — публикуется сразу. Вне кадра, но
    /// посреди разбора корня (ImpactWave уступил кадр приложения между кадрами) — тоже сразу: новые поля входят
    /// уравновешенными (поля носителя — см. <c>ILogicCarrier.ManagedFields</c>, наборы счётчиков — нулевые), поэтому
    /// идущему корню безразличны. При снятии сбоя ImpactWave делегат сорванного корня уже не придёт — отложенное
    /// отбрасывается без публикации.
    /// </summary>
    internal static class PendingFieldsController
    {
        private static readonly List<BasePawn> FlushBuffer = new();

        /// <summary>Подписка на снятие сбоя ImpactWave — при регистрации подсистем; повторная — без дублей</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SubscribeOnSessionStart()
        {
            ImpactWaveBus.OnFaultReset -= DropPending;
            ImpactWaveBus.OnFaultReset += DropPending;
        }

        /// <summary>Снятие сбоя ImpactWave: отложенное сорванного корня отбрасывается без публикации</summary>
        private static void DropPending() => BaseState.PendingFieldPawns.Clear();

        /// <summary>Поля пешки изменились: вне кадра — опубликовать сейчас, изнутри кадра — отложить</summary>
        internal static void Changed(BasePawn pawn)
        {
            if (BaseState.Frame != null)
                BaseState.PendingFieldPawns.Add(pawn);
            else
                pawn.RebuildFields();
        }

        /// <summary>Опубликовать отложенное — первый шаг делегата корня, вне кадра</summary>
        internal static void Flush()
        {
            if (BaseState.PendingFieldPawns.Count == 0)
                return;

            FlushBuffer.AddRange(BaseState.PendingFieldPawns);
            BaseState.PendingFieldPawns.Clear();
            try
            {
                foreach (var pawn in FlushBuffer)
                    pawn.RebuildFields();
            }
            finally
            {
                FlushBuffer.Clear();
            }
        }
    }
}
