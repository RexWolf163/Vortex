using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Вклады в удар: спросить величину у логик той же способности, сложить и оставить след в журнале. След — для
    /// разработчика, расчёт его не читает.
    /// </summary>
    internal static class HitContributionController
    {
        /// <summary>
        /// Сложить вклады удара по цели и записать каждый в журнал кадра. Не входят нулевые и те, чей порог здоровья цель
        /// не прошла
        /// </summary>
        /// <param name="hit">Удар с вкладами</param>
        /// <param name="tag">Какие вклады: метка силы удара или шанса крита</param>
        /// <param name="damageType">Тип урона удара</param>
        /// <param name="attacker">Пешка-владелец способности</param>
        /// <param name="target">Цель</param>
        /// <param name="metadata">Метаданные текущего кадра</param>
        /// <returns>Сумма, целые проценты или процентные пункты</returns>
        /// <exception cref="InvalidOperationException">Основа отклонила запись</exception>
        internal static int Collect(HitComposition hit, string tag, DamageType damageType, ExamplePawn attacker,
            ExamplePawn target, CallMetadata metadata)
        {
            var kind = hit.Hit.TargetKind.GetType();
            var sum = 0;
            foreach (var (contribution, conditions) in hit.Contributions)
            {
                if (contribution.Tag != tag || !TargetStateController.IsHealthAllowed(target, conditions))
                    continue;
                var value = contribution.GetValue(attacker, target, damageType);
                if (value == 0)
                    continue;
                AbilityJournal.Write(metadata, tag, new HitContribution(kind, target, value));
                sum = checked(sum + value);
            }

            return sum;
        }

        /// <summary>
        /// Под метками вкладов писала только сама способность: чужая запись на удар не действует, и её автор об этом не
        /// узнал бы. Кадр уже закрыт, поэтому видны записи реакций с любым приоритетом
        /// </summary>
        /// <param name="metadata">Метаданные кадра удара или запроса предрасчёта</param>
        /// <param name="ability">Способность — исполнитель кадра</param>
        /// <exception cref="InvalidOperationException">Запись чужого автора или с чужим содержимым</exception>
        internal static void CheckAuthors(CallMetadata metadata, TraitInstance ability)
        {
            foreach (var tag in HitContributionLogic.ContributionTags)
                AbilityJournal.ReadOwn<HitContribution>(metadata, tag, ability);
        }
    }
}
