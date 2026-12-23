using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Носитель основы: исполнитель подготовки (логик нет — подготовка ничего не пишет) и автор подписей и записей журнала основы. В наборы пешек не входит; полей нет.
    /// </summary>
    internal sealed class BaseCarrier : ILogicCarrier
    {
        /// <summary>Единственный экземпляр — как носитель логик, наравне с остальными</summary>
        internal static readonly ILogicCarrier Instance = new BaseCarrier();

        private static readonly ImpactField[] NoFields = new ImpactField[0];

        private BaseCarrier()
        {
        }

        /// <inheritdoc />
        public IReadOnlyList<ImpactField> ManagedFields => NoFields;

        /// <inheritdoc />
        public void CollectLogics(string callKind, List<SlotLogic> buffer)
        {
        }

        /// <inheritdoc />
        public void CollectReactions(List<SlotLogic> buffer)
        {
        }

        /// <inheritdoc />
        public override string ToString() => "носитель основы";
    }
}
