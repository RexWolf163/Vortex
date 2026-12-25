using System;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.CharacterBattle;

namespace Vortex.BattleSystem.Examples.Squad.Controllers
{
    /// <summary>
    /// Находит героев отряда для боя, который собирается из сохранения: участник узнаётся по Id персонажа.
    /// </summary>
    internal sealed class SquadParticipantAdapter : IBattleParticipantAdapter
    {
        /// <summary>Участник-герой по Id персонажа</summary>
        /// <param name="guid">Id персонажа из снимка боя; пустой — не найден</param>
        /// <param name="participant">Участник; при <c>false</c> — null</param>
        /// <returns>false — такого персонажа в отряде нет, штатно</returns>
        public bool TryFind(string guid, out IBattleParticipant participant)
        {
            foreach (var hero in SquadController.Heroes)
                if (string.Equals(hero.Character.Id, guid, StringComparison.Ordinal))
                {
                    participant = CharacterParticipant.CreateHero(hero.Character);
                    return true;
                }

            participant = null;
            return false;
        }
    }
}
