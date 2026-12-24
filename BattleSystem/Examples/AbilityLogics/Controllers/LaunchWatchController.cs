using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Слежение за боевыми запусками: какие начались и ещё не кончились. Запуск, который сорвался посреди действия,
    /// уводит бой в «Отказ»: часть его шагов уже изменила пешек. О предрасчётах не знает.
    /// </summary>
    /// <remarks>
    /// Цел ли запуск, решают основа и черты: сорванный — исключение плана, предел шагов, отказ основы, предел волны в любом
    /// корне его действия — события «запуск завершён» не даёт и остаётся в списке. Если ImpactWave затих, а список не
    /// пуст, — запуск сорван.
    /// </remarks>
    internal static class LaunchWatchController
    {
        /// <summary>Идущие запуски; у запуска из логики действие общее с тем, кто его начал, поэтому пара</summary>
        private static readonly List<(TraitInstance Ability, BattleAction Action)> Running = new();

        /// <summary>Есть идущие запуски</summary>
        internal static bool HasRunning => Running.Count > 0;

        /// <summary>Забыть все запуски: вход в «бой» и выход из него, старт сессии</summary>
        internal static void Reset() => Running.Clear();

        /// <summary>Запуск начал расчёт</summary>
        /// <param name="ability">Способность</param>
        /// <param name="action">Действие запуска; у запуска из логики — общее с тем, кто его начал</param>
        internal static void Add(TraitInstance ability, BattleAction action) => Running.Add((ability, action));

        /// <summary>
        /// Запуск кончился. Запуска может не быть в списке: его план кончился, не поставив ни одного шага, — это не ошибка
        /// </summary>
        /// <param name="launch">Запуск</param>
        internal static void Remove(AbilityLaunch launch)
        {
            var index = Running.FindIndex(running => ReferenceEquals(running.Ability, launch.Ability) &&
                                                     ReferenceEquals(running.Action, launch.Action));
            if (index >= 0)
                Running.RemoveAt(index);
        }

        /// <summary>
        /// Простой боя: идущих запусков быть не может. Проверяется до того, как бой примет снимок, — иначе недоигранный
        /// запуск попал бы в сохранение
        /// </summary>
        /// <exception cref="InvalidOperationException">Запуск сорвался; бой уходит в «Отказ» сам</exception>
        internal static void CheckIdle()
        {
            if (!HasRunning)
                return;

            var (ability, action) = Running[0];
            throw new InvalidOperationException(action.IsBroken
                ? $"{ability}: запуск исполнен не целиком — волну его действия оборвал предел ImpactWave, какой — в логе " +
                  "выше."
                : $"{ability}: запуск не дошёл до конца плана — причина в логе выше.");
        }
    }
}
