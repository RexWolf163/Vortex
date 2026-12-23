using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Execution;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Список реакций пешки для ImpactWave: обёртки реакций носителя создаются при его входе в «действует» и
    /// сбрасываются при выходе (состав реакций действующего носителя неизменен, пока он действует); список пересобирается
    /// целиком вне корня — реакции действующих носителей по порядку подключения, затем реакции основы.
    /// </summary>
    internal static class PawnReactionController
    {
        private static readonly List<SlotLogic> Buffer = new();

        /// <summary>Носитель записи вошёл в «действует»: собрать его реакции в обёртки</summary>
        internal static void EnterActive(BasePawn pawn, CarrierEntry entry)
        {
            if (Buffer.Count != 0)
                throw new InvalidOperationException("Повторный вход в сбор реакций носителя.");

            try
            {
                using (BaseState.EnterCollecting())
                    entry.Carrier.CollectReactions(Buffer);

                object signature = new Signature(entry.Carrier, CallKinds.Reaction);
                var reactions = new List<IImpactReaction>(Buffer.Count);
                foreach (var logic in Buffer)
                    reactions.Add(new CarrierReaction(pawn, entry.Carrier, logic, signature));
                entry.Reactions = reactions;
            }
            finally
            {
                Buffer.Clear();
            }
        }

        /// <summary>Носитель записи вышел из «действует»: обёртки сброшены</summary>
        internal static void LeaveActive(CarrierEntry entry) => entry.Reactions = null;

        /// <summary>
        /// Пересобрать список реакций пешки: новый список собирается целиком, затем заменяет содержимое того же
        /// экземпляра (его держит ImpactWave). Только вне кадра
        /// </summary>
        internal static void Rebuild(BasePawn pawn)
        {
            if (BaseState.Frame != null)
                throw new InvalidOperationException("Список реакций пешки пересобирается только вне кадра.");

            var rebuilt = new List<IImpactReaction>();
            foreach (var entry in pawn.CarrierEntries)
                if (entry.Status == CarrierStatus.Active)
                    rebuilt.AddRange(entry.Reactions);
            rebuilt.AddRange(pawn.BaseReactions);

            var list = pawn.ReactionList;
            list.Clear();
            list.AddRange(rebuilt);
        }
    }
}
