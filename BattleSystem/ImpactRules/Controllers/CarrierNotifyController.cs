using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Оповещение о смене набора носителей (<see cref="BasePawn.OnCarriersChanged"/>): изменённые пешки копятся до
    /// завершения ближайшего корня, каждая оповещает один раз. Исключение подписчика не перехватывается: пешки, до которых
    /// рассылка не дошла, оповестит следующий корень. При снятии сбоя ImpactWave накопленное отбрасывается: завершения
    /// сорванного корня уже не будет
    /// </summary>
    internal static class CarrierNotifyController
    {
        /// <summary>Подписка на снятие сбоя ImpactWave — при регистрации подсистем; повторная — без дублей</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SubscribeOnSessionStart()
        {
            ImpactWaveBus.OnFaultReset -= DropChanged;
            ImpactWaveBus.OnFaultReset += DropChanged;
        }

        private static void DropChanged() => BaseState.CarrierChangedPawns.Clear();

        /// <summary>Набор носителей пешки или статус одного из них изменился</summary>
        internal static void MarkChanged(BasePawn pawn) => BaseState.CarrierChangedPawns.Add(pawn);

        /// <summary>Оповестить об изменённых пешках; только вне кадра, при завершении корня</summary>
        internal static void Publish()
        {
            if (BaseState.CarrierChangedPawns.Count == 0)
                return;

            foreach (var pawn in new List<BasePawn>(BaseState.CarrierChangedPawns))
                if (BaseState.CarrierChangedPawns.Remove(pawn))
                    pawn.CallOnCarriersChanged();
        }
    }
}
