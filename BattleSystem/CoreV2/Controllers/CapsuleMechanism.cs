using System;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Logics;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Механизм капсулы над источником слотов (ТЗ 1.1 «Капсула», механизм О4; И-Л3; отклонения О-23, О-33, О-86):
    /// сверка типов входа у логик, отвечающих на вид обращения, до шагов правил носителя (<see cref="Admit{TState,TSource}"/>);
    /// вызов логик слот-списка — отбор по виду и id слота, проверка цепочки источников, вызов в порядке слотов с записью
    /// вызова «вид, чей вызов, логика» на стеке (<see cref="Run{TState,TSource}"/>).
    /// </summary>
    /// <remarks>
    /// Вызывающие. Обе операции зовёт только тело капсулы владельца слот-списка — капсула описания баффа (правила О5)
    /// и капсула способности (AbilitySystem v2): сначала <see cref="Admit{TState,TSource}"/>, затем шаги правил носителя
    /// (поиск или создание экземпляра, отключённый — выход), затем <see cref="Run{TState,TSource}"/>, затем шаги после
    /// вызова (клапан снятия). Саму капсулу вызывают только операции ядра, положив запись капсулы (без логики, того же
    /// вида) на стек: <see cref="CalculationRunController.Call"/> (корневой кадр и вложенные ветки — из логики и от
    /// правил), <see cref="CalculationRunController.RunRoot"/>, <see cref="CalculationRunController.PollTurn"/>,
    /// <see cref="CalculationRunController.PollRound"/>,
    /// <see cref="CalculationRunController.IdleTick"/>, <see cref="CalculationRunController.Recalculate"/> (проходы
    /// пересчёта), цикл кадра внутри них (реакции update, отложенные срабатывания trigger, проходы пересчёта на
    /// закрытии), <see cref="BattleBoundaryController.EnterBattle"/>, <see cref="BattleBoundaryController.ExitBattle"/>.
    /// Публичного входа на одну логику нет: вызов логики закрыт (<c>SlotLogic&lt;TState&gt;.Invoke</c> —
    /// <c>protected internal</c>) — так вид, стек вызовов, цепочка и автор не обходятся.
    /// <para>Сигналов нет. Отката через <c>try/finally</c> нет: исключение логики оставляет запись на стеке — контекст
    /// испорчен (отклонение О-35). Ядро однопоточно: операции не потокобезопасны (О-56).</para>
    /// <para>Не входит: поиск носителя логики (экземпляра) и построение источника слотов; стэкинг и клапан; режим
    /// системы (его проверяют операции ядра, вызывающие капсулу).</para>
    /// </remarks>
    public static class CapsuleMechanism
    {
        /// <summary>
        /// Сверить типы входа: у каждой логики источника, отвечающей на вид входа (<see cref="SlotLogic.CallKinds"/>;
        /// для <see cref="CallKind.Trigger"/> — только слот <see cref="CapsuleCall.SlotId"/>), источник и цели должны
        /// быть объявленных типов (<see cref="SlotLogic.SourceType"/>, <see cref="SlotLogic.TargetType"/>); тип
        /// источника — только у видов с внешним источником (<see cref="HasExternalSource"/>). Несовпадение — ранний
        /// выход: ошибка в лог, факт <see cref="FactKind.EarlyExit"/> (ТЗ 1.1, 6б), результат <c>false</c>
        /// </summary>
        /// <typeparam name="TState">Состояние доступа логики к носителю</typeparam>
        /// <typeparam name="TSource">Источник слотов — <c>readonly struct</c> владельца слот-списка</typeparam>
        /// <param name="call">Вход обращения, построенный ядром</param>
        /// <param name="slots">Источник слотов описания</param>
        /// <returns>Типы входа совпали — капсула продолжает; <c>false</c> — капсула выходит без шагов правил и вызова
        /// логик</returns>
        /// <remarks>
        /// Зовёт тело капсулы первым шагом — до шагов правил носителя (до поиска или создания экземпляра), чтобы ранний
        /// выход не оставлял побочных эффектов. Ворота — те же, что у <see cref="Run{TState,TSource}"/>: на вершине стека
        /// вызовов — запись капсулы без логики того же вида, что и вход; вызов из логики — исключение. Других побочных
        /// эффектов, кроме лога и факта при несовпадении, нет; логики не вызываются. Повторный вызов на том же входе
        /// даёт тот же результат.
        /// </remarks>
        /// <exception cref="InvalidOperationException">На вершине стека не запись капсулы без логики того же вида (стек
        /// пуст, вызов из логики, вид не совпал)</exception>
        public static bool Admit<TState, TSource>(in CapsuleCall call, in TSource slots)
            where TSource : struct, ISlotSource<TState>
        {
            RequireCapsuleTop(call);
            var count = slots.Count;
            for (var p = 0; p < count; p++)
            {
                var logic = slots.SlotAt(p);
                if (!Responds(logic, call) || InputMatches(logic, call))
                    continue;
                var ctx = call.Context;
                Log.Print(LogLevel.Error,
                    $"Капсула «{call.Kind}», носитель «{call.CarrierId}»: слот «{logic.SlotId}» ({logic.GetType().Name}) " +
                    "не принимает тип источника или целей входа — ранний выход.", null);
                // при применении на новом носитель входа — заявка правил носителя, не цель (О-89)
                ctx.AddFact(FactKind.EarlyExit, LogicAuthor.None, logic.Key, call.Source,
                    call.CarrierId == null ? null : call.Bearer, call.CarrierId, null);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Вызвать логики источника слотов на одно обращение: в порядке позиций (И-Л3) — логики, отвечающие на вид входа
        /// (<see cref="SlotLogic.CallKinds"/>; для <see cref="CallKind.Trigger"/> — только слот
        /// <see cref="CapsuleCall.SlotId"/>); логика, чей автор уже в цепочке источников кадра или среди авторов записей
        /// логик на стеке вызовов, не вызывается — факт пропуска (И-Р3, О-61; сверка автора — по правилам предиката
        /// цепочки О2); для каждой вызываемой — запись вызова (вид, <paramref name="self"/>, логика) на стек, вызов
        /// логики с состоянием своей позиции, снятие записи
        /// </summary>
        /// <typeparam name="TState">Состояние доступа логики к носителю</typeparam>
        /// <typeparam name="TSource">Источник слотов — <c>readonly struct</c> владельца слот-списка</typeparam>
        /// <param name="call">Вход обращения, построенный ядром</param>
        /// <param name="self">Чей вызов: своя капсула, носитель и id носителя логики. При <see cref="CallKind.Apply"/>
        /// — id созданного экземпляра (во входе его нет, ТЗ 1.1) или существующего (индикация, О-62): ссылку строят
        /// правила носителя (для баффа — О5) публичным конструктором <see cref="CapsuleRef"/>; для прочих видов
        /// носитель и id совпадают с <see cref="CapsuleCall.Bearer"/> и <see cref="CapsuleCall.CarrierId"/></param>
        /// <param name="slots">Источник слотов описания; позиции — порядок слотов</param>
        /// <remarks>
        /// Зовёт тело капсулы после <see cref="Admit{TState,TSource}"/> и шагов правил носителя. Ворота: на вершине стека
        /// вызовов — запись капсулы без логики того же вида, что и вход (её кладёт операция ядра, вызвавшая капсулу);
        /// вызов из логики — исключение. Типы входа уже сверены <see cref="Admit{TState,TSource}"/>: несовпадение здесь —
        /// нарушение контракта. Проверка цепочки — для всех видов, кроме проходов пересчёта (кадра там нет, О-96):
        /// применение — по id слота (пресет + слот, О-61), срабатывание — по цепочке кадра-причины (О-97 В2), прочие —
        /// по автору целиком; к цепочке добавляются авторы записей логик на стеке. Во вход логики механизм подставляет
        /// носитель и id носителя из <paramref name="self"/> (О-90): логика видит своего носителя во всех видах, заявку
        /// правил при применении на новом — нет. После возврата вызывающий находит: вершина стека — прежняя запись капсулы; вклады, коррекции,
        /// отложенные вызовы и факты логик — в текущем кадре и отчёте. Повторный вход: логика может звать вложенный
        /// вызов (<see cref="CalculationRunController.Call"/>, ветка из логики), тело капсулы — вложенный вызов от правил
        /// (<see cref="CalculationRunController.Call"/>, ветка от правил) — механизм входит повторно. Вложенные вызовы
        /// идут в тот же кадр и цепочку кадра не наращивают: цикл внутри кадра («A накладывает B, B накладывает A») обрывают
        /// авторы логик на стеке вызовов (О-61); предел глубины вызовов (О-67) — защита от падения, не механизм
        /// остановки.
        /// </remarks>
        /// <exception cref="InvalidOperationException">На вершине стека не запись капсулы без логики того же вида (стек
        /// пуст, вызов из логики, вид не совпал); для видов кроме применения <paramref name="self"/> не совпадает с
        /// носителем и id носителя входа; источник или цель не объявленного логикой типа; предел глубины вызовов
        /// достигнут (О-67)</exception>
        public static void Run<TState, TSource>(in CapsuleCall call, in CapsuleRef self, in TSource slots)
            where TSource : struct, ISlotSource<TState>
        {
            RequireCapsuleTop(call);
            var kind = call.Kind;
            if (kind != CallKind.Apply && !self.IsSameCarrier(call.Bearer, call.CarrierId))
                throw new InvalidOperationException(
                    $"Механизм капсулы «{kind}»: «чей вызов» (носитель «{self.CarrierId}») не совпадает с носителем входа " +
                    $"«{call.CarrierId}». {call.Context.CallTrace()}");
            var ctx = call.Context;
            var isPass = CallWriteMatrix.IsRecalcPass(kind);
            var count = slots.Count;
            for (var p = 0; p < count; p++)
            {
                var logic = slots.SlotAt(p);
                if (!Responds(logic, call))
                    continue;
                if (!InputMatches(logic, call))
                    throw new InvalidOperationException(
                        $"Механизм капсулы «{kind}»: слот «{logic.SlotId}» не принимает тип источника или целей — типы " +
                        "входа сверяет Admit до шагов правил носителя.");
                if (!isPass)
                {
                    var author = new LogicAuthor(self.CarrierId, logic.SlotId);
                    if (ChainRules.IsBlocked(ctx, kind, author))
                    {
                        ctx.AddFact(FactKind.ReactionSkipped, author, logic.Key, call.Source, self.Bearer, self.CarrierId,
                            null);
                        continue;
                    }
                }

                var entry = new CallEntry(kind, self, logic);
                ctx.PushCall(entry);
                var input = new CapsuleCall(kind, call.Source, call.Targets, ctx, self.Bearer, self.CarrierId,
                    call.SlotId, call.IdleElapsed);
                logic.Invoke(in input, slots.StateFor(p));
                ctx.PopCall(entry);
            }
        }

        /// <summary>
        /// Ворота механизма: на вершине стека вызовов — запись капсулы (с капсулой, без логики) того же вида, что и вход
        /// </summary>
        /// <exception cref="InvalidOperationException">Контекста нет; стек пуст; на вершине — запись логики, запись
        /// вызова владельца или другой вид</exception>
        private static void RequireCapsuleTop(in CapsuleCall call)
        {
            var ctx = call.Context ?? throw new InvalidOperationException(
                "Механизм капсулы: вход без контекста (default) — вход строит только ядро.");
            var top = ctx.TopCall();
            if (!top.IsCapsule || top.Kind != call.Kind)
                throw new InvalidOperationException(
                    $"Механизм капсулы «{call.Kind}»: на вершине стека не запись капсулы того же вида (вызов из логики, " +
                    $"вызов владельца или вид не совпал). {ctx.CallTrace()}");
        }

        /// <summary>Логика отвечает на вход: вид объявлен; для срабатывания — только слот входа</summary>
        private static bool Responds(SlotLogic logic, in CapsuleCall call) =>
            logic.CallKinds.Contains(call.Kind) &&
            (call.Kind != CallKind.Trigger || string.Equals(logic.SlotId, call.SlotId, StringComparison.Ordinal));

        /// <summary>
        /// Вид с внешним источником: применение, update, срабатывание — источник приходит извне (накладывающий,
        /// источник кадра), его тип логика объявляет <see cref="SlotLogic.SourceType"/>. У снятия, опросов хода и круга,
        /// границы боя, такта Idle и проходов пересчёта источник — сам носитель или участник (О-97 В3): тип источника
        /// для них не сверяется, иначе логика {применение, снятие} с источником «накладывающий» не снималась бы
        /// правилами, клапаном и на выходе из боя. Одно место правила для <see cref="Admit{TState,TSource}"/> и
        /// <see cref="Run{TState,TSource}"/>
        /// </summary>
        /// <param name="kind">Вид обращения</param>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool HasExternalSource(CallKind kind) => kind switch
        {
            CallKind.Apply or CallKind.Update or CallKind.Trigger => true,
            CallKind.Remove or CallKind.TurnStart or CallKind.TurnEnd or CallKind.RoundStart or CallKind.RoundEnd
                or CallKind.BattleEnter or CallKind.BattleExit or CallKind.IdleTick or CallKind.RecalcAdditive
                or CallKind.RecalcMultiplicative => false,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид обращения.")
        };

        /// <summary>
        /// Источник и цели входа — объявленных логикой типов (null-тип — любой) — одно место сверки типов входа; тип
        /// источника — только у видов с внешним источником (<see cref="HasExternalSource"/>)
        /// </summary>
        private static bool InputMatches(SlotLogic logic, in CapsuleCall call)
        {
            var sourceType = logic.SourceType;
            if (sourceType != null && HasExternalSource(call.Kind) && !sourceType.IsInstanceOfType(call.Source))
                return false;
            var targetType = logic.TargetType;
            if (targetType == null)
                return true;
            var targets = call.Targets;
            for (var i = 0; i < targets.Count; i++)
                if (!targetType.IsInstanceOfType(targets[i]))
                    return false;
            return true;
        }
    }
}
