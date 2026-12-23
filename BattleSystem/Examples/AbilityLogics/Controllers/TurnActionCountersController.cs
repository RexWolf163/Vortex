using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Запись счётчиков действий пешки за ход. Что было действием — атака или умение — и когда обнулять, решает
    /// вызывающий; проверок, лога и событий здесь нет.
    /// </summary>
    /// <remarks>Запись не откатывается: если волна сорвалась после неё, счётчик остаётся увеличенным.</remarks>
    internal static class TurnActionCountersController
    {
        /// <summary>Ещё одно оплаченное применение обычной атаки</summary>
        /// <param name="counters">Счётчики пешки</param>
        internal static void AddAttack(this TurnActionCounters counters) => counters.Attacks++;

        /// <summary>Ещё одно оплаченное применение умения</summary>
        /// <param name="counters">Счётчики пешки</param>
        internal static void AddSkill(this TurnActionCounters counters) => counters.Skills++;

        /// <summary>Оба счётчика в ноль</summary>
        /// <param name="counters">Счётчики пешки</param>
        internal static void Reset(this TurnActionCounters counters)
        {
            counters.Attacks = 0;
            counters.Skills = 0;
        }
    }
}
