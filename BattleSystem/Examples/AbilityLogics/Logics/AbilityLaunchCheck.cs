using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Комплектная проверка запуска: владелец жив, не заблокирован, и каждому виду цели, который выбирает игрок, есть
    /// кого предложить. Ответ «можно» несёт этих пешек.
    /// </summary>
    /// <remarks>
    /// Цену проверяет не она, а волна предрасчёта: до волны черты ещё не назвали свои влияния. Чей сейчас ход, она тоже не
    /// смотрит — за это отвечает тот, кто запускает. При запуске её спрашивают дважды: сразу и в волне, перед оплатой.
    /// Способности павшей пешки нужна своя проверка.
    /// <para>Своя проверка тоже судит о каждой пешке отдельно, а не о сочетании выбранных: если она запретит сочетание,
    /// основа отклонит пробу с ним, и бой уйдёт в «Отказ». Сочетание запрещает черта — записью «запрет» с причиной в кадре
    /// предрасчёта, когда <see cref="ForecastData.IsLaunch"/>: выбранные цели видны ей в данных кадра, а проба получит ответ
    /// «нельзя».</para>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class AbilityLaunchCheck : LaunchCheckStrategy
    {
        /// <summary>Описание проверки</summary>
        public override string Description => "Владелец жив и не заблокирован, каждому виду цели есть кого выбрать.";

        /// <summary>Проверить запуск</summary>
        /// <param name="ability">Способность</param>
        /// <param name="candidates">Кандидаты в цели от спрашивающего</param>
        /// <param name="callerData">Не читается</param>
        protected override LaunchCheckAnswer Check(TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            object callerData)
        {
            var hero = AbilitySlotsController.GetOwner(ability);
            if (hero.IsDead())
                return LaunchCheckAnswer.Denied(AbilityRefusalReasons.Dead);
            if (hero.IsBlocked())
                return LaunchCheckAnswer.Denied(AbilityRefusalReasons.Blocked);

            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            var offered = new List<ExamplePawn>();
            var allowed = TargetsController.GetAllowed(hero, kinds);
            foreach (var group in TargetsController.GetSelectable(allowed, kinds).Groups)
            {
                var found = TargetsController.GetChosen(group.Pawns, candidates);
                if (found.Count == 0)
                    return LaunchCheckAnswer.Denied(AbilityRefusalReasons.NoTarget);
                TargetsController.AddMissing(offered, found);
            }

            return LaunchCheckAnswer.Allowed(offered);
        }
    }
}
