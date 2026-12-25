using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Bus
{
    /// <summary>
    /// Вход за предрасчётами, пробами и числами способностей и за условиями логик баффа. Предрасчёт — чтение и два
    /// события, «пересчитаны» и «устарели»: по запросу его не считают, когда считать, решает его контроллер. Проба, числа
    /// и условия — только по запросу.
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
        /// Предрасчёты способностей пешки пересчитаны и актуальны на начало рассылки; одно событие на пешку. Способностей
        /// у неё нет — событие всё равно приходит, а набор пуст
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Приходит в начале хода «управление», после каждого запуска способности и после изгнания любой пешки. Не
        /// сразу: пересчёт начинается на втором кадре, когда расчёт волн затих, и сам занимает время. Пока поднят признак
        /// превью, он не начинается — ждёт опускания.</item>
        /// <item>Подписчику можно всё: запустить способность, закончить ход, поднять признак превью и просить пробу.
        /// Поднять признак откажет ImpactWave, если волна уже ждёт в очереди: её поставил предыдущий подписчик или
        /// способность запустили, пока шёл пересчёт. Без этого риска признак поднимают на следующем кадре, когда
        /// ImpactWave свободен.</item>
        /// <item>После заявки конца хода не приходит: пересчёт прерывается. Но заявить конец мог предыдущий подписчик
        /// этой же рассылки, и <see cref="AbilityForecast.IsActual"/> этого не отражает: перед запуском способности
        /// подписчик проверяет <see cref="ICurrentTurn.IsEnding"/>.</item>
        /// <item>После запуска способности событие может не прийти. Запуск отклонён (<see cref="LaunchOutcome.Rejected"/>),
        /// оборван до первого шага (<see cref="LaunchOutcome.Aborted"/>) или его вызов бросил исключение — это видно
        /// сразу, ждать нечего. Позже событие отменяют гибель или изгнание ходящей, заявка конца её хода и выход из «боя»,
        /// в том числе «Отказ» при обрыве на следующих шагах: ждать событие без другого выхода нельзя.</item>
        /// <item>Предрасчёты остаются актуальными, пока не начался расчёт первого шага запуска, — в том числе сразу
        /// после возврата из вызова. Запустили способность, пока считалась последняя волна пересчёта, — событие придёт, а
        /// запуск ещё ждёт в очереди. Повторный запуск блокирует вызывающий.</item>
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
        /// Способности пешки в порядке её черт; первая — базовая атака. Предрасчётов не ждёт: действуют ли они сейчас и
        /// можно ли применить, говорит <see cref="GetForecast"/>
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Новый список</returns>
        public static IReadOnlyList<TraitInstance> GetAbilities(ExamplePawn pawn) =>
            AbilitySlotsController.GetAbilities(pawn);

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

        /// <summary>
        /// Числа способности для показа: урон, шансы, сила и срок баффов, цена. Считаются при каждом вызове по нынешним
        /// параметрам владельца, без цели: сопротивления и вклады от состояния цели сюда не входят
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Порядок — порядок логик в способности, цена в конце. Несколько ударов — несколько одинаковых чисел.</item>
        /// <item>Урон — без крита. Цена — из последнего предрасчёта, с влияниями черт; предрасчёта нет или отказ
        /// вынесен до расчёта цены — из настройки способности.</item>
        /// <item>Работает и вне боя. При поднятом признаке превью параметры — от пробы, поэтому числа под ним не
        /// берут.</item>
        /// </list>
        /// </remarks>
        /// <param name="ability">Способность</param>
        /// <returns>Новый список; чисел у логик нет — пустой</returns>
        /// <exception cref="ArgumentNullException">Нет способности</exception>
        /// <exception cref="InvalidOperationException">Черта — не способность или собрана неверно</exception>
        public static IReadOnlyList<AbilityValue> GetValues(TraitInstance ability) =>
            AbilityValuesController.Get(ability);

        /// <summary>
        /// Какие логики баффа дают числа способности, которая его накладывает, и под каким эффектом они придут из
        /// <see cref="GetValues"/>. Самих чисел нет: они зависят от пешки и силы
        /// </summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку</param>
        /// <returns>Новый список в порядке слотов</returns>
        public static IReadOnlyList<(IBuffValueSource Source, BuffEffect Effect)> GetBuffValueSources(
            IReadOnlyList<SlotLogic> behaviour) => AbilityValuesController.GetBuffSources(behaviour);

        /// <summary>
        /// Условия логики баффа: шанс и порог здоровья из слотов прямо над ней. Правила — те же, что в способности
        /// </summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку</param>
        /// <param name="logic">Логика из этих слотов</param>
        /// <returns>Условия; над логикой их нет — шанс 100, порога нет</returns>
        /// <exception cref="InvalidOperationException">Условия в этих слотах стоят неверно</exception>
        public static LogicConditions GetConditions(IReadOnlyList<SlotLogic> behaviour, SlotLogic logic) =>
            LogicConditionsController.Get(behaviour, logic);

        /// <summary>Логика баффа, к которой относится эта: ближайшая ниже, которая сама не относится к другой</summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку</param>
        /// <param name="logic">Логика из этих слотов</param>
        /// <returns>null — ниже такой логики нет или слот пуст</returns>
        public static SlotLogic GetGoverned(IReadOnlyList<SlotLogic> behaviour, IGoverningLogic logic) =>
            LogicConditionsController.GetGoverned(behaviour, logic);

        /// <summary>Какие условия в слотах баффа стоят неверно, по фразе на каждое; верно все — ничего</summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку; пустых нет</param>
        /// <param name="violations">Нарушения — дописываются в конец</param>
        public static void CheckConditions(IReadOnlyList<SlotLogic> behaviour, List<string> violations) =>
            LogicConditionsController.Collect(behaviour, violations);

        /// <summary>
        /// Проба: что получится, если применить способность к этим целям сейчас. Тот же запуск, что в бою, но при поднятом
        /// признаке превью: настоящие значения не меняются
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Признак поднимает и опускает просящий (<c>BattleBus.SetPreview</c>). Поднят — <c>Value</c> пешек показывает
        /// результат пробы, и держится он, пока признак не опустят.</item>
        /// <item>Следующая проба под тем же признаком продолжает прошлую, и итог у них общий, от настоящих значений. Просят
        /// её после ответа прошлой: шаги двух идущих проб чередуются, и в итог первой попала бы часть второй. Чтобы
        /// сравнить варианты, между пробами признак опускают и поднимают снова.</item>
        /// <item>Перебор целей и способностей — дело просящего. Предрасчёт от пробы не устаревает.</item>
        /// <item>Ответ приходит не больше одного раза, обычно позже возврата, а отмена бывает и до него. Проба оборвалась
        /// по ошибке, бой ушёл в «Отказ» или выключился изнутри её расчёта — ответа нет: об этом говорит смена этапа
        /// боя.</item>
        /// <item>Исключение получателя итога уводит бой в «Отказ», как у подписчиков событий.</item>
        /// </list>
        /// </remarks>
        /// <param name="ability">Способность с актуальным предрасчётом и ответом «можно»</param>
        /// <param name="selectedTargets">
        /// Выбранные цели — из <see cref="AbilityForecast.SelectableTargets"/>; способность цели не выбирает — пустой список
        /// </param>
        /// <param name="finished">
        /// Получает итог; null — проба отменена: признак опустили раньше её конца, обычно и при выходе из боя. Из ответа
        /// «отменена» признак не поднять: новую пробу начинают на следующем кадре
        /// </param>
        /// <exception cref="ArgumentNullException">Нет способности, списка целей или получателя</exception>
        /// <exception cref="ArgumentException">
        /// В списке целей пустой элемент или повтор, либо число или вид целей не те, что нужны способности
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Признак превью не поднят, актуального предрасчёта нет, он отвечает «нельзя» или проверка запуска отклонила цели.
        /// Проба не начата, бой не изменился
        /// </exception>
        public static void RunTrial(TraitInstance ability, IReadOnlyList<ExamplePawn> selectedTargets,
            Action<AbilityTrial> finished) => AbilityTrialController.Run(ability, selectedTargets, finished);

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
