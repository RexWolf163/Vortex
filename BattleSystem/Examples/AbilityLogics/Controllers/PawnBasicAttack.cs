using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Обычная атака пешки — параметры урона её первой способности. По ним бьют способности «доля обычной атаки»; баффы
    /// «от атаки источника» читают их при наложении.
    /// </summary>
    /// <remarks>
    /// Базовая атака стоит у пешки первой способностью, и с пешки её не снимают: иначе обычной атакой молча станет
    /// следующая способность с таким же ударом. Если параметры обычной атаки кто-то читает, в первой способности нужен
    /// ровно один <see cref="BasicAttackHit"/>: удар другого вида его не заменяет. Счёту действий хватает места в списке —
    /// первая способность в нём всегда атака.
    /// </remarks>
    public static class PawnBasicAttack
    {
        /// <summary>
        /// Параметры урона обычной атаки: удар обычной атаки первой способности в списке черт пешки. Действует ли эта
        /// способность сейчас, не важно
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Ключ силы, тип урона и множитель; не хранить — перечитывать</returns>
        /// <exception cref="ArgumentNullException">Нет пешки</exception>
        /// <exception cref="InvalidOperationException">
        /// У пешки нет способностей, первая собрана неверно, или в ней не ровно один удар обычной атаки
        /// </exception>
        public static HitMeasure GetMeasure(ExamplePawn pawn)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn));

            var ability = FindFirstAbility(pawn) ?? throw new InvalidOperationException(
                $"Обычная атака: у пешки {pawn} нет способностей.");
            return GetHit(ability).Measure;
        }

        /// <summary>
        /// Эта способность — обычная атака своей пешки: стоит у неё первой. Верно ли она собрана, не проверяется
        /// </summary>
        /// <param name="ability">Способность</param>
        internal static bool IsBasicAttack(TraitInstance ability) =>
            ReferenceEquals(FindFirstAbility(AbilitySlotsController.GetOwner(ability)), ability);

        private static TraitInstance FindFirstAbility(ExamplePawn pawn)
        {
            var abilities = AbilitySlotsController.GetAbilities(pawn);
            return abilities.Count > 0 ? abilities[0] : null;
        }

        private static BasicAttackHit GetHit(TraitInstance ability)
        {
            BasicAttackHit found = null;
            foreach (var hit in AbilitySlotsController.GetComposition(ability).Hits)
            {
                if (hit.Hit is not BasicAttackHit basic)
                    continue;
                if (found != null)
                    throw new InvalidOperationException(
                        $"Обычная атака: в первой способности {ability} больше одного удара обычной атаки.");
                found = basic;
            }

            return found ?? throw new InvalidOperationException(
                $"Обычная атака: первая способность {ability} — без удара обычной атаки ({nameof(BasicAttackHit)}). " +
                "Базовая атака должна стоять первой в списке способностей пешки.");
        }
    }
}
