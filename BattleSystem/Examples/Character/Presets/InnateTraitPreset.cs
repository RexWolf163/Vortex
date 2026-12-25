using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Traits.Presets;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Пресет врождённой черты: поведение и реакции, которые действуют весь бой. Черту назначают в общем списке
    /// настроек персонажей; пешка получает её при рождении.
    /// </summary>
    [CreateAssetMenu(fileName = "InnateTrait", menuName = "Database/Battle/Innate Trait")]
    public sealed class InnateTraitPreset : TraitPreset<InnateTraitDefinition>
    {
    }
}
