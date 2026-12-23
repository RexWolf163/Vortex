using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Bus
{
    /// <summary>
    /// Вход за предрасчётами способностей: чтение и два события — «пересчитаны» и «устарели». Пересчёта по запросу нет:
    /// когда считать, решает контроллер предрасчёта.
    /// </summary>
    /// <remarks>
    /// Рассылка событий — по подписчику, по снимку подписчиков: подписка из рассылки действует со следующей, отписанный
    /// из рассылки текущую ещё получит. Исключение подписчика пишется в лог и остальных не останавливает, бой уходит в
    /// «Отказ». Подписчик-<c>MonoBehaviour</c> отписывается сам: статическое событие держит его живым.
    /// </remarks>
    public static class AbilityLogicsBus
    {
        private static Action<ExamplePawn> _forecastsUpdated;
        private static Action<ExamplePawn> _forecastsOutdated;

        /// <summary>
        /// Предрасчёты способностей пешки пересчитаны вместе с пробами и актуальны на начало рассылки; одно событие на
        /// пешку. Способностей у неё нет — событие всё равно приходит, а набор пуст
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Приходит в начале хода «управление», после каждого запуска способности и после изгнания любой пешки. Не
        /// сразу: пересчёт начинается на втором кадре, когда расчёт волн затих, и сам занимает время.</item>
        /// <item>Подписчику можно всё: запустить способность, закончить ход.</item>
        /// <item>После заявки конца хода не приходит: пересчёт прерывается. Но заявить конец мог предыдущий подписчик
        /// этой же рассылки, и <see cref="AbilityForecast.IsActual"/> этого не отражает: перед запуском способности
        /// подписчик проверяет <see cref="ICurrentTurn.IsEnding"/>.</item>
        /// <item>После запуска способности событие может не прийти. Запуск отклонён (<see cref="LaunchOutcome.Rejected"/>),
        /// оборван до первого шага (<see cref="LaunchOutcome.Aborted"/>) или его вызов бросил исключение — это видно
        /// сразу, ждать нечего. Позже событие отменяют гибель или изгнание ходящей, заявка конца её хода и выход из «боя»,
        /// в том числе «Отказ» при обрыве на следующих шагах: ждать событие без другого выхода нельзя. Пробы предрасчёта
        /// сами событий запуска не поднимают, а боевой запуск отменяет идущую пробу — пересчёт начнётся заново.</item>
        /// <item>Предрасчёты остаются актуальными, пока не начался расчёт первого шага запуска, — в том числе сразу
        /// после возврата из вызова. Повторный запуск блокирует вызывающий.</item>
        /// <item>По той же причине <see cref="AbilityForecast.IsActual"/> не показывает, что способность уже запустил
        /// предыдущий подписчик этой рассылки. Поэтому действует за пешку один подписчик, остальные только
        /// читают.</item>
        /// </list>
        /// </remarks>
        public static event Action<ExamplePawn> OnForecastsUpdated
        {
            add => _forecastsUpdated += value;
            remove => _forecastsUpdated -= value;
        }

        /// <summary>
        /// Предрасчёты пешки устарели: все уже помечены, содержимое — от прошлого расчёта; одно событие на пешку
        /// </summary>
        /// <remarks>
        /// Приходит в том числе изнутри расчёта удара, поэтому подписчик только читает: ни запуска способностей, ни
        /// операций боя. Действовать — по <see cref="OnForecastsUpdated"/>. При выходе из боя события нет: предрасчёты
        /// убираются, об этом говорит смена этапа боя
        /// </remarks>
        public static event Action<ExamplePawn> OnForecastsOutdated
        {
            add => _forecastsOutdated += value;
            remove => _forecastsOutdated -= value;
        }

        /// <summary>
        /// Предрасчёт способности; можно ли по нему решать, говорит <see cref="AbilityForecast.IsActual"/>
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <returns>Предрасчёт; null — способность в этом бою ещё не считали, бой окончен или черта не способность</returns>
        /// <exception cref="ArgumentNullException">Нет способности</exception>
        public static AbilityForecast GetForecast(TraitInstance ability) => AbilityForecastController.Get(ability);

        /// <summary>
        /// Предрасчёты способностей пешки в порядке её черт. После её хода остаются прошлые, помеченные неактуальными
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>
        /// Новый список; пустой — пешку в этом бою ещё не считали, способностей у неё нет или бой окончен
        /// </returns>
        /// <exception cref="ArgumentNullException">Нет пешки: вне хода ходящей пешки нет</exception>
        public static IReadOnlyList<AbilityForecast> GetForecasts(ExamplePawn pawn) =>
            AbilityForecastController.GetAll(pawn);

        /// <summary>Разослать «пересчитаны»; первое исключение подписчика вызывающий передаёт в «Отказ» боя</summary>
        /// <param name="pawn">Пешка, чьи предрасчёты пересчитаны</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyUpdated(ExamplePawn pawn) =>
            Notify(_forecastsUpdated, pawn, nameof(OnForecastsUpdated));

        /// <summary>
        /// Разослать «устарели» — после пометки всех предрасчётов пешки; первое исключение подписчика вызывающий
        /// передаёт в «Отказ» боя
        /// </summary>
        /// <param name="pawn">Пешка, чьи предрасчёты устарели</param>
        /// <returns>Первое исключение подписчика; null — подписчики отработали без исключений</returns>
        internal static Exception NotifyOutdated(ExamplePawn pawn) =>
            Notify(_forecastsOutdated, pawn, nameof(OnForecastsOutdated));

        private static Exception Notify(Action<ExamplePawn> subscribers, ExamplePawn pawn, string eventName)
        {
            if (subscribers == null)
                return null;

            Exception first = null;
            foreach (var subscriber in subscribers.GetInvocationList())
            {
                try
                {
                    ((Action<ExamplePawn>)subscriber)(pawn);
                }
                catch (Exception exception)
                {
                    AbilityLogicsTools.Error($"{eventName} subscriber failed: {exception}");
                    first ??= exception;
                }
            }

            return first;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            _forecastsUpdated = null;
            _forecastsOutdated = null;
        }
    }
}
