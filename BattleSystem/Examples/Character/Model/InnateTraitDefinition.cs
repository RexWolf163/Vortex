using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Описание врождённой черты — рабочая копия её пресета. Черта действует весь бой: её не применяют,
    /// как способность, и срока, как у баффа, у неё нет. Своих данных сверх общей части черты нет.
    /// </summary>
    public sealed class InnateTraitDefinition : TraitDefinition
    {
    }
}
