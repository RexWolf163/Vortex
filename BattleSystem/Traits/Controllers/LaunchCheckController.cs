using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Доступность способности: действует ли она, что ответила её проверка запуска и подходят ли цели. Один разбор — для
    /// запроса проверки и для запуска. Ничего не меняет.
    /// </summary>
    internal static class LaunchCheckController
    {
        /// <summary>
        /// Разбор запроса проверки: способности нет в наборе своей пешки или она не действует — «нет» с ключом «не
        /// действует» без вопроса к стратегии; иначе ответ стратегии. Незаданный ответ, «нет» с пустым ключом или
        /// допустимые цели вне кандидатов — ошибка в лог и «нет» с ключом нарушения контракта проверки
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="candidates">Кандидаты в цели</param>
        /// <param name="callerData">Данные спрашивающего</param>
        /// <returns>Разобранный ответ: «нет» всегда с непустым ключом</returns>
        /// <exception cref="System.InvalidOperationException">Проверка способности спросила сама себя</exception>
        internal static LaunchCheckAnswer Check(TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            object callerData)
        {
            if (!IsActive(ability))
                return LaunchCheckAnswer.Denied(LaunchRejectReasons.Inactive);

            var strategy = ((AbilityDefinition)ability.Definition).LaunchCheck;
            LaunchCheckAnswer answer;
            using (StrategyCallController.EnterCheck(ability))
                answer = strategy.Check(ability, candidates, callerData);

            if (!answer.IsAllowed)
            {
                if (answer.IsDefined)
                    return answer;

                TraitsTools.Error($"Проверка запуска {strategy.GetType().Name} способности {ability} не задала ответ " +
                                  "или ответила «нет» без ключа причины.");
                return LaunchCheckAnswer.Denied(LaunchRejectReasons.CheckContractViolation);
            }

            if (IsSubset(answer.AllowedTargets, candidates))
                return answer;

            TraitsTools.Error($"Проверка запуска {strategy.GetType().Name} способности {ability} вернула допустимые " +
                              "цели вне кандидатов.");
            return LaunchCheckAnswer.Denied(LaunchRejectReasons.CheckContractViolation);
        }

        /// <summary>Способность есть в наборе своей пешки и действует</summary>
        /// <param name="ability">Способность</param>
        internal static bool IsActive(TraitInstance ability)
        {
            var carriers = ability.Owner.Carriers;
            for (var i = 0; i < carriers.Count; i++)
            {
                var entry = carriers[i];
                if (ReferenceEquals(entry.Carrier, ability))
                    return entry.Status == CarrierStatus.Active;
            }

            return false;
        }

        /// <summary>Каждая пешка подмножества есть в наборе (по ссылке)</summary>
        /// <param name="subset">Проверяемые пешки</param>
        /// <param name="set">Набор</param>
        internal static bool IsSubset(IReadOnlyList<BasePawn> subset, IReadOnlyList<BasePawn> set)
        {
            for (var i = 0; i < subset.Count; i++)
            {
                var found = false;
                for (var j = 0; j < set.Count && !found; j++)
                    found = ReferenceEquals(subset[i], set[j]);
                if (!found)
                    return false;
            }

            return true;
        }
    }
}
