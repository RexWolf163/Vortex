using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Описание баффа — рабочая копия пресета баффа: общая часть черты и слот-список реакций сверки новичка.
    /// </summary>
    /// <remarks>
    /// Непустоту списка сверки проверяет DataTests, виды кадра его реакций — самопроверка пресета; отличать новичка на
    /// своей пешке — дело конкретных реакций.
    /// </remarks>
    public sealed class BuffDefinition : TraitDefinition
    {
        /// <summary>Слот-список реакций сверки новичка, в порядке слотов</summary>
        public SlotList NewcomerCheck { get; private set; }
    }
}
