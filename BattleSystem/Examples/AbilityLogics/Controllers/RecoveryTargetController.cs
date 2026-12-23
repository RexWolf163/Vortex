using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>Состояние цели, от которого зависит восстановление: какие на ней дебаффы. Только чтение.</summary>
    internal static class RecoveryTargetController
    {
        /// <summary>
        /// Действующие дебаффы пешки: черты с признаком «дебафф», без повторов. Новый список при каждом вызове
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <exception cref="InvalidOperationException">Признак «дебафф» дал не черта, или сбор отказал</exception>
        internal static List<TraitInstance> GetDebuffs(ExamplePawn pawn)
        {
            var signs = new List<Modifier>();
            TargetStateController.CollectSign(pawn, ExampleModifierKeys.Debuff, signs);
            var debuffs = new List<TraitInstance>();
            foreach (var sign in signs)
            {
                var trait = sign.Author as TraitInstance ?? throw new InvalidOperationException(
                    $"Пешка {pawn.Id}: признак «{sign.ParameterKey}» дал {sign.Author}, а не черта.");
                if (!debuffs.Contains(trait))
                    debuffs.Add(trait);
            }

            return debuffs;
        }
    }
}
