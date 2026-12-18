using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции хода расчёта одного действия (ТЗ 2.1, 1.1 «Кадр реакции», «Опрос моментов», 2.3, 2.6; отклонения
    /// О-81…О-101): вызов капсулы по стеку вызовов (диспетчер: корневой кадр, вложенный вызов из логики, вложенный вызов
    /// от правил носителя из тела капсулы), опрос моментов хода и круга, такт Idle, пересчёт участников вне кадра,
    /// запрос пересчёта участника, ворота операций владельца правил носителей. Ведёт процесс; модели пишет только через
    /// их контроллеры.
    /// </summary>
    /// <remarks>
    /// Корневые операции (все, кроме вложенных веток диспетчера <see cref="Call"/>;
    /// <see cref="RequestRecalc"/> — пересчёт по правилам <see cref="Recalculate"/> только в ветке немедленного
    /// пересчёта)
    /// держат на стеке вызовов запись вызова владельца (без логики, <c>default</c>-капсула) всё время своей работы:
    /// любое исключение внутри оставляет контекст испорченным (<see cref="CalculationContext.IsCorrupted"/>,
    /// отклонение О-35) — следующая корневая операция на нём — исключение; контекст и нейтральные копии выбрасывают.
    /// Исключения предпроверок публичных входов (аргументы, ворота, режим) бросаются до записи вызова владельца и
    /// контекст не портят. Отката через <c>try/finally</c> нет. Сигналов нет: дерево кадров и отчёт владелец забирает
    /// сам после действия (<see cref="CalculationContextController.GetRoot"/>, <see cref="ReportController.TakeReport"/>;
    /// И-О1). Ядро однопоточно: операции не потокобезопасны (О-56).
    /// <para>Два входа вызова капсулы: диспетчер <see cref="Call"/> выбирает ветку по стеку вызовов (корневой кадр,
    /// вложенный из логики, вложенный от правил; О-91, О-101); <see cref="RunRoot"/> — вход владельца с воротами
    /// «стек пуст» над веткой корневого кадра (запуск изнутри идущего расчёта — исключение, а не вложенный вызов).
    /// Запись вызова классифицируется в одном месте — предикатами записи (<c>CallEntry.IsOwner</c>, <c>IsCapsule</c>,
    /// <c>IsLogic</c>); проход пересчёта — запись капсулы или логики вида прохода
    /// (<see cref="CallWriteMatrix.IsRecalcPass"/>, В10). Правила носителей не выводят положение на стеке сами: их
    /// операции владельца зовут ворота <see cref="RequireOwnerOperation"/> (О-98 К2).</para>
    /// <para>Не входит: граница боя (<see cref="BattleBoundaryController"/>); механизм вызова логик слот-списка
    /// (<see cref="CapsuleMechanism"/>); цикл кадра (<see cref="FrameCycle"/>); пересчёт одного участника
    /// (<see cref="RecalcPass"/>); создание контекста (<see cref="CalculationContextController.Create"/>) и выдача
    /// отчёта; листовые операции логик (вклад, коррекция, отложенный вызов, бросок, факт); правила баффов.</para>
    /// </remarks>
    public static class CalculationRunController
    {
        /// <summary>
        /// Вызвать капсулу — применение или снятие — по стеку вызовов (диспетчер, О-91, О-101). Ветка выбирается по
        /// вершине стека: стек пуст — корневой кадр (как <see cref="RunRoot"/>); на вершине — запись логики — вложенный
        /// вызов из логики; на вершине — запись капсулы без логики — вложенный вызов от правил носителя из тела капсулы;
        /// на стеке только запись вызова владельца — исключение
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="kind">Вид: <see cref="CallKind.Apply"/> или <see cref="CallKind.Remove"/>; моменты хода и круга
        /// — <see cref="PollTurn"/>, <see cref="PollRound"/></param>
        /// <param name="capsule">Капсула, привязанная к носителю; не <c>default</c></param>
        /// <param name="source">Источник воздействия; не null</param>
        /// <param name="targets">Цели воздействия; обход <c>for</c>. Корневой кадр копирует их один раз (собственный
        /// массив кадра, после возврата не хранятся); вложенный вызов не копирует — цели живут только на время вызова
        /// (кадр не открывается, О-97 В8)</param>
        /// <remarks>
        /// Зовут правила носителей (для баффа — О5), которым безразлично, откуда пришёл вызов: наложение и снятие баффа
        /// (<c>ApplyBuff</c>, <c>RemoveBuff</c>) от владельца, из логики и из тела капсулы (например, наложение из
        /// тела капсулы способности по правилам AbilitySystem v2), а также шаги правил до и после
        /// <see cref="CapsuleMechanism.Run{TState,TSource}"/> в теле капсулы. Режимы во всех ветках — Бой и Idle
        /// (таблица «режим × вид», <see cref="CallModeRules"/>, по режиму действия контекста).
        /// <para><b>Корневой кадр</b> (стек пуст): кадр действия разрешается целиком, как у <see cref="RunRoot"/>; запись
        /// вызова владельца — на стеке всё время операции (см. класс). Владелец, которому нужна защита от запуска изнутри
        /// идущего расчёта, зовёт <see cref="RunRoot"/>. После возврата: новый корневой кадр в конце дерева, факты — в
        /// отчёте, контекст снова чист.</para>
        /// <para><b>Вложенный из логики</b> (на вершине — запись логики; правила носителя от имени логики внутри её
        /// вызова): вклады и факты идут в текущий кадр; вид текущего вызова сохраняется и восстанавливается (О-22).
        /// Допустим из логики любого вида, кроме проходов пересчёта. Снятие экземпляра, чей вызов (запись капсулы или
        /// логики с тем же носителем и id) исполняется на стеке, — исключение: логика снимает такой экземпляр запросом
        /// снятия (клапан) — снятие пройдёт в конце вызова по правилам (О-97 В1). После возврата вызывающая логика
        /// находит: вершина стека — снова её вызов; вклады, отложенные вызовы и факты — в текущем кадре и отчёте.</para>
        /// <para><b>Вложенный от правил</b> (на вершине — запись капсулы без логики; решение правил, не логики): вклады и
        /// факты идут в текущий кадр; вид текущего вызова сохраняется и восстанавливается (О-22). Сценарии: снятие
        /// экземпляра по открытому клапану в конце вызова (ТЗ 2.5; с автором клапана — <see cref="CallOnBehalf"/>,
        /// О-109); снятие прежнего экземпляра при Replace и Refresh
        /// (ТЗ 1.2); снятие на выходе из боя (обнуление, индикация); вызов логик применения индицированного баффа на
        /// входе в бой — <see cref="CallKind.Apply"/> на существующем экземпляре, источник — носитель (О-62); наложение и
        /// снятие баффа из тела капсулы способности. Допустим из тела капсулы любого вида, кроме проходов пересчёта.
        /// Снятие экземпляра, чей вызов исполняется на стеке, допустимо (замена, клапан, выход из боя): логики внешнего
        /// вызова доигрывают в отсоединённый экземпляр, правила после вызова находят экземпляр повторным поиском
        /// (О-97 В1). Исключение — на стеке уже идёт снятие этого носителя (запись вида <see cref="CallKind.Remove"/> с
        /// тем же носителем и id): повторное снятие во время снятия запрещено, иначе логики снятия выполнились бы дважды
        /// и факт решения записан дважды (О-99). После возврата тело вызывающей капсулы находит: вершина стека — снова её
        /// запись капсулы; вклады, отложенные вызовы и факты — в текущем кадре и отчёте.</para>
        /// <para>Во всех ветках: из прохода пересчёта (на стеке — запись капсулы или логики вида прохода) — исключение
        /// (И-Р4, О-96 Б8-4). Повторный вход — вложенный во вложенный до предела глубины вызовов (О-67); вложенная
        /// капсула входит в механизм повторно (<see cref="CapsuleMechanism.Admit{TState,TSource}"/>,
        /// <see cref="CapsuleMechanism.Run{TState,TSource}"/>); цикл через новые экземпляры внутри кадра обрывает
        /// проверка авторов на стеке вызовов — авторов записей логик и авторов «от имени» записей капсул
        /// (<see cref="CallOnBehalf"/>, О-109) — вместе с цепочкой кадра (пресет + слот, О-61), непредусмотренный —
        /// предохранитель глубины (О-67). Исключения предпроверок (аргументы, ветка, И-Р4, режим, О-97 В1, О-99)
        /// бросаются до вызова капсулы. На испорченном контексте (остаток записей логики или капсулы после исключения)
        /// ветка выбирается по остатку и не гарантирована — такой контекст и его нейтральные копии выбрасывают
        /// (О-35).</para>
        /// </remarks>
        /// <exception cref="ArgumentException">Капсула не задана (<c>default</c>)</exception>
        /// <exception cref="ArgumentNullException">Источник, цели или элемент целей — null (во всех ветках)</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вид — не применение и не снятие</exception>
        /// <exception cref="InvalidOperationException">На стеке только запись вызова владельца (вне логики и тела
        /// капсулы); ветка корневого кадра — контекст испорчен (О-35); на стеке проход пересчёта (И-Р4); вид недопустим
        /// в режиме действия (И-Р8); ветка из логики — снятие экземпляра, чей вызов исполняется на стеке (снимите
        /// запросом снятия — клапаном, О-97 В1); ветка от правил — снятие носителя, чьё снятие уже исполняется на стеке
        /// (О-99); предел глубины вызовов достигнут (О-67)</exception>
        public static void Call(this CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets) =>
            Dispatch(ctx, kind, capsule, source, targets, LogicAuthor.None);

        /// <summary>
        /// Вложенный вызов от правил носителя от имени автора (О-109): как ветка «от правил» диспетчера
        /// <see cref="Call"/>, но запись капсулы
        /// на стеке несёт автора <paramref name="onBehalf"/> — проверка цепочки (О-61) считает его автором на стеке
        /// (для применения — по слоту, для прочих видов — целиком), как автора записи логики
        /// </summary>
        /// <param name="ctx">Контекст расчёта — вход вызывающей капсулы</param>
        /// <param name="kind">Вид: <see cref="CallKind.Apply"/> или <see cref="CallKind.Remove"/></param>
        /// <param name="capsule">Капсула, привязанная к носителю; не <c>default</c></param>
        /// <param name="source">Источник воздействия; не null</param>
        /// <param name="targets">Цели воздействия; не копируются — живут только на время вызова</param>
        /// <param name="onBehalf">Автор решения правил; не <see cref="LogicAuthor.None"/></param>
        /// <remarks>
        /// Зовут правила носителя из тела капсулы, когда решение правил исполняет запрос логики (для баффа — снятие по
        /// клапану от имени его автора, ТЗ 2.5: «первый открывший клапан — автор снятия»); снятие правилами без такого
        /// запроса (замена, выход из боя) идёт без автора — обычным <c>Call</c>. Так цикл «логика применения открывает
        /// клапан → логика снятия накладывает тот же пресет» обрывает проверка цепочки, а не предохранитель глубины.
        /// Ворота, режимы, запреты и то, что находит вызывающий, — как у ветки «от правил» <c>Call</c>.
        /// </remarks>
        /// <exception cref="ArgumentException">Капсула не задана (<c>default</c>); автор не задан
        /// (<see cref="LogicAuthor.None"/>); на вершине стека не запись капсулы (автор «от имени» — только у вложенного
        /// вызова от правил)</exception>
        /// <exception cref="ArgumentNullException">Источник, цели или элемент целей — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вид — не применение и не снятие</exception>
        /// <exception cref="InvalidOperationException">На стеке проход пересчёта (И-Р4); вид недопустим в режиме
        /// действия (И-Р8); снятие носителя, чьё снятие уже исполняется на стеке (О-99); предел глубины вызовов
        /// достигнут (О-67)</exception>
        public static void CallOnBehalf(this CalculationContext ctx, CallKind kind, in CapsuleRef capsule,
            object source, IReadOnlyList<object> targets, LogicAuthor onBehalf)
        {
            if (onBehalf.IsNone)
                throw new ArgumentException("Вызов от имени автора: автор не задан.", nameof(onBehalf));
            if (ctx.CallStack.Count == 0 || !ctx.TopCall().IsCapsule)
                throw new ArgumentException(
                    "Вызов от имени автора — только вложенный вызов от правил из тела капсулы (на вершине стека — запись " +
                    $"капсулы). {ctx.CallTrace()}", nameof(onBehalf));
            Dispatch(ctx, kind, capsule, source, targets, onBehalf);
        }

        /// <summary>Диспетчер ветки по вершине стека; автор «от имени» — только ветке от правил</summary>
        private static void Dispatch(CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets, LogicAuthor onBehalf)
        {
            if (ctx.CallStack.Count == 0)
            {
                RootCall(ctx, kind, capsule, source, targets);
                return;
            }

            var top = ctx.TopCall();
            if (top.IsLogic)
            {
                NestedCall(ctx, kind, capsule, source, targets, false, LogicAuthor.None);
                return;
            }

            if (top.IsCapsule)
            {
                NestedCall(ctx, kind, capsule, source, targets, true, onBehalf);
                return;
            }

            throw new InvalidOperationException(
                $"Вызов капсулы «{kind}»: на вершине стека — запись вызова владельца (вне логики и тела капсулы; " +
                $"между кадрами корневой операции вызов недопустим). {ctx.CallTrace()}");
        }

        /// <summary>
        /// Открыть корневой кадр действия вызовом капсулы и разрешить его целиком: вклады логик вида
        /// <paramref name="kind"/> → реакции update (участник-источник, затем каждая цель; логики из цепочки кадра не
        /// вызываются — факт пропуска) → закрытие (сведение накопителей → пересчёт отмеченных участников → факты) →
        /// последствия (отложенные вызовы по порядку, каждый — дочерний кадр, разрешается целиком до следующего). Одна
        /// форма корневого кадра: и прогон капсулы описания, и собственные вклады владельца через капсулу владельца
        /// (оплата, восполнение — ТЗ 2.7). Удар способности и собственные вклады владельца — вид
        /// <see cref="CallKind.Apply"/>. Серия ударов — последовательные вызовы на одном контексте
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова (стек вызовов пуст)</param>
        /// <param name="kind">Вид: <see cref="CallKind.Apply"/> или <see cref="CallKind.Remove"/>; моменты хода и круга
        /// — <see cref="PollTurn"/>, <see cref="PollRound"/></param>
        /// <param name="capsule">Капсула, привязанная к носителю; не <c>default</c></param>
        /// <param name="source">Источник воздействия; не null</param>
        /// <param name="targets">Цели воздействия; обход <c>for</c>, копируются внутри один раз (собственный массив
        /// кадра), после возврата не хранятся</param>
        /// <remarks>
        /// Зовёт владелец расчёта (бой, ИИ, карта) вне вызова; правила баффов — для наложения и снятия из владельца
        /// (<c>ApplyBuff</c>, <c>RemoveBuff</c> — через <see cref="Call"/>). Режимы — Бой и Idle (таблица «режим × вид»,
        /// <see cref="CallModeRules"/>, по режиму действия контекста). Держит запись вызова владельца на стеке всё время
        /// операции (см. класс). После возврата владелец находит: новый корневой кадр в конце дерева
        /// (<see cref="CalculationContextController.RootCount"/>) с итогами по меткам, изменениями полей и дочерними
        /// кадрами; факты — в отчёте; контекст снова чист. Повторный вход из логики или капсулы — исключение (вложенный
        /// вызов — через диспетчер <see cref="Call"/>, ветки из логики и от правил). Ворота повторного входа — «стек
        /// вызовов пуст» (О-96 Б8-12); серия ударов — <see cref="RunRoot"/> на каждый удар, зовёт владелец; иная форма
        /// серии — шов AbilitySystem v2.
        /// </remarks>
        /// <exception cref="ArgumentException">Капсула не задана (<c>default</c>)</exception>
        /// <exception cref="ArgumentNullException">Источник, цели или элемент целей — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вид — не применение и не снятие</exception>
        /// <exception cref="InvalidOperationException">Контекст испорчен (О-35); стек вызовов не пуст (вызов из логики
        /// или капсулы); вид недопустим в режиме действия (И-Р8); предел глубины вызовов достигнут (О-67)</exception>
        public static void RunRoot(this CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets)
        {
            RequireEmptyStack(ctx, "Корневой кадр");
            RootCall(ctx, kind, capsule, source, targets);
        }

        /// <summary>
        /// Опрос момента хода участника: капсулы опрашиваемых носителей логик участника
        /// (<see cref="ICalculationParticipant.CollectPolled"/>) по порядку; каждая — свой корневой кадр с пустой
        /// цепочкой, последствия разрешаются до следующей капсулы. Решения по счётчикам (тики, истечение) принимают
        /// капсулы
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова</param>
        /// <param name="kind">Вид: <see cref="CallKind.TurnStart"/> или <see cref="CallKind.TurnEnd"/></param>
        /// <param name="participant">Модель участника — пешка, чей ход</param>
        /// <remarks>
        /// Зовёт бой (часы хода) вне вызова. Режим — только Бой. Держит запись вызова владельца на стеке всё время
        /// операции (см. класс): исключение между кадрами опроса оставляет контекст испорченным. Опрос — по снимку
        /// опрашиваемых на начало: капсула экземпляра, снятого раньше в этом опросе, выходит без эффекта (факт
        /// <see cref="FactKind.DeferredCancelled"/>), наложенный в опросе не опрашивается. Кадр опроса: источник —
        /// участник, целей нет (О-97 В3). После возврата владелец
        /// находит: корневые кадры опроса в конце дерева по порядку капсул, факты — в отчёте, контекст снова чист.
        /// Повторный вход из логики или капсулы — исключение.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Участник — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вид — не начало и не конец хода</exception>
        /// <exception cref="InvalidOperationException">Контекст испорчен (О-35); стек вызовов не пуст; режим действия —
        /// не Бой (И-Р8)</exception>
        public static void PollTurn(this CalculationContext ctx, CallKind kind, object participant)
        {
            RequireEmptyStack(ctx, "Опрос хода");
            ctx.RequireClean();
            if (kind != CallKind.TurnStart && kind != CallKind.TurnEnd)
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Опрос хода: вид — начало или конец хода.");
            if (participant == null)
                throw new ArgumentNullException(nameof(participant));
            PollUnderOwner(ctx, kind, null, participant, 0);
        }

        /// <summary>
        /// Опрос момента круга: участники по порядку списка, у каждого — капсулы опрашиваемых носителей логик
        /// (<see cref="ICalculationParticipant.CollectPolled"/>) по порядку; каждая — свой корневой кадр с пустой
        /// цепочкой, последствия разрешаются до следующей капсулы
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова</param>
        /// <param name="kind">Вид: <see cref="CallKind.RoundStart"/> или <see cref="CallKind.RoundEnd"/></param>
        /// <param name="participants">Модели участников боя; обход <c>for</c>, не хранятся</param>
        /// <remarks>
        /// Зовёт бой (часы круга) вне вызова. Режим — только Бой. Держит запись вызова владельца на стеке всё время
        /// операции (см. класс): исключение между кадрами опроса оставляет контекст испорченным. Опрос участника — по
        /// снимку его опрашиваемых (см. <see cref="PollTurn"/>). После возврата владелец
        /// находит: корневые кадры опроса в конце дерева по порядку участников и капсул, факты — в отчёте, контекст снова
        /// чист. Повторный вход из логики или капсулы — исключение.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Список участников или его элемент — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вид — не начало и не конец круга</exception>
        /// <exception cref="InvalidOperationException">Контекст испорчен (О-35); стек вызовов не пуст; режим действия —
        /// не Бой (И-Р8)</exception>
        public static void PollRound(this CalculationContext ctx, CallKind kind, IReadOnlyList<object> participants)
        {
            RequireEmptyStack(ctx, "Опрос круга");
            ctx.RequireClean();
            if (kind != CallKind.RoundStart && kind != CallKind.RoundEnd)
                throw new ArgumentOutOfRangeException(nameof(kind), kind,
                    "Опрос круга: вид — начало или конец круга.");
            RequireParticipants(participants);
            PollUnderOwner(ctx, kind, participants, null, 0);
        }

        /// <summary>
        /// Такт Idle: прошедшее игровое время вне боя передаётся капсулам опрашиваемых носителей логик участников
        /// (<see cref="ICalculationParticipant.CollectPolled"/>) во входе вызова
        /// (<see cref="CapsuleCall.IdleElapsed"/>); каждая капсула — свой корневой кадр, вклады — кадрами; отложенные
        /// вызовы и срабатывания запрещены (И-Р8)
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова</param>
        /// <param name="participants">Модели участников; обход <c>for</c>, не хранятся</param>
        /// <param name="idleElapsed">Прошедшее игровое время ×100 секунд, не меньше 0</param>
        /// <remarks>
        /// Зовёт владелец карты вне вызова. Режим — только Idle и не пауза (снимок паузы контекста): в паузе тактов нет.
        /// Логики копят время в данных своего носителя (метаданные баффа). Держит запись вызова владельца на стеке всё
        /// время операции (см. класс). Опрос участника — по снимку его опрашиваемых (см. <see cref="PollTurn"/>). После
        /// возврата владелец находит: корневые кадры такта в конце дерева, факты — в
        /// отчёте, контекст снова чист. Повторный вход из логики или капсулы — исключение.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Список участников или его элемент — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Прошедшее время меньше 0</exception>
        /// <exception cref="InvalidOperationException">Контекст испорчен (О-35); стек вызовов не пуст; режим действия —
        /// не Idle или пауза (И-Р8); логика ставит отложенный вызов (И-Р8)</exception>
        public static void IdleTick(this CalculationContext ctx, IReadOnlyList<object> participants, int idleElapsed)
        {
            RequireEmptyStack(ctx, "Такт Idle");
            ctx.RequireClean();
            RequireParticipants(participants);
            if (idleElapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(idleElapsed), idleElapsed,
                    "Такт Idle: прошедшее время меньше 0.");
            PollUnderOwner(ctx, CallKind.IdleTick, participants, null, idleElapsed);
        }

        /// <summary>
        /// Пересчитать участников вне кадра (ТЗ 2.3): по каждому — поля и капсулы участвующих носителей логик
        /// (<see cref="ICalculationParticipant.CollectRecalc"/>), сброс производных к базе, аддитивный и
        /// мультипликативный проходы в порядке из настроек, одно округление, запись текущего производного
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова</param>
        /// <param name="participants">Модели участников; обход <c>for</c>, не хранятся</param>
        /// <remarks>
        /// Зовёт владелец модели вне вызова: в Загрузке — после связывания наборов носителей логик; в Idle; в Бою — вне
        /// кадра. Режимы — Загрузка, Idle и Бой вне кадра: на стеке — только
        /// запись вызова владельца этой операции, вид <see cref="CallKind.RecalcAdditive"/> (уточнение О-33, О-86; О-97
        /// В10). В Бою участвуют действующие и не отключённые
        /// носители, в Idle и Загрузке — только с модификаторами вне боя (ТЗ 2.3 п.5; пересчёт в Загрузке — вне боя,
        /// О-96 Б8-9; сохранение во время боя — шов Battle v2). Пересчёт входы не меняет (И-Р4): отметка на
        /// пересчёт и вложенный вызов в проходах — исключение. Держит запись вызова владельца на стеке всё время операции (см. класс).
        /// После возврата владелец находит: текущие значения производных участников записаны, лист пересчёта закрыт,
        /// контекст снова чист. Повторный вход из логики или капсулы — исключение.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Список участников или его элемент — null</exception>
        /// <exception cref="InvalidOperationException">Контекст испорчен (О-35); стек вызовов не пуст (вызов из логики,
        /// капсулы или кадра); поле участника не настроено или собрано дважды</exception>
        /// <exception cref="OverflowException">Переполнение при сведении проходов</exception>
        public static void Recalculate(this CalculationContext ctx, IReadOnlyList<object> participants)
        {
            RequireEmptyStack(ctx, "Пересчёт");
            ctx.RequireClean();
            RequireParticipants(participants);
            CallModeRules.Require(ctx.Mode, ctx.Paused, CallKind.RecalcAdditive);

            var owner = new CallEntry(CallKind.RecalcAdditive, default, null);
            ctx.PushCall(owner);
            var outOfBattle = CallModeRules.IsOutOfBattle(ctx.Mode);
            for (var i = 0; i < participants.Count; i++)
                RecalcPass.Run(ctx, participants[i], outOfBattle, null);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Запросить пересчёт участника (ТЗ 2.3, И-Б4). Ветка — по стеку вызовов: на стеке проход пересчёта (запись
        /// капсулы или логики вида прохода — в кадре или в <see cref="Recalculate"/>) — исключение (И-Р4); на стеке
        /// есть запись капсулы или логики (кадр открыт) — отметка участника на пересчёт
        /// (<see cref="CalculationContextController.MarkRecalc"/>), пересчитает закрытие кадра; стек пуст — немедленный
        /// пересчёт участника по правилам <see cref="Recalculate"/> под своей записью вызова владельца (вид
        /// <see cref="CallKind.RecalcAdditive"/>); на стеке только запись вызова владельца — исключение (ветка
        /// недостижима: между кадрами корневой операции чужого кода нет)
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="participant">Модель участника</param>
        /// <remarks>
        /// Зовут правила носителей, которым нужен пересчёт вне решения логики (для баффа — отключение и включение
        /// экземпляра, О5): решение «отметить или пересчитать сейчас» принимает только эта операция (О-87). Ветка
        /// немедленного пересчёта — режимы и участвующие носители — как у <see cref="Recalculate"/>. После возврата
        /// вызывающий находит: ветка отметки — участник отмечен (повтор — без эффекта); ветка немедленного пересчёта —
        /// текущие значения производных участника записаны. Повторный вход: из прохода пересчёта — исключение в любой
        /// ветке (пересчёт входы не меняет, И-Р4), так немедленный пересчёт не входит сам в себя.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Участник — null</exception>
        /// <exception cref="InvalidOperationException">На стеке проход пересчёта (И-Р4); на стеке только запись вызова
        /// владельца. Ветка немедленного пересчёта: контекст испорчен (О-35); поле участника не настроено или собрано
        /// дважды</exception>
        /// <exception cref="OverflowException">Ветка немедленного пересчёта: переполнение при сведении
        /// проходов</exception>
        public static void RequestRecalc(this CalculationContext ctx, object participant)
        {
            if (participant == null)
                throw new ArgumentNullException(nameof(participant));
            RequireNoRecalcPass(ctx, "Запрос пересчёта", null);
            if (HasCallRecord(ctx))
            {
                ctx.MarkRecalc(participant);
                return;
            }

            if (ctx.CallStack.Count != 0)
                throw new InvalidOperationException(
                    "Запрос пересчёта: на стеке только запись вызова владельца — между кадрами корневой операции " +
                    $"запрос недостижим. {ctx.CallTrace()}");
            ctx.RequireClean();
            CallModeRules.Require(ctx.Mode, ctx.Paused, CallKind.RecalcAdditive);
            var owner = new CallEntry(CallKind.RecalcAdditive, default, null);
            ctx.PushCall(owner);
            RecalcPass.Run(ctx, participant, CallModeRules.IsOutOfBattle(ctx.Mode), null);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Ворота операции владельца по стеку вызовов — без побочных эффектов (О-98 К2): стек пуст — контекст должен
        /// быть чист (<see cref="CalculationContext.IsCorrupted"/>); на стеке проход пересчёта (запись капсулы или
        /// логики вида прохода) — исключение (И-Р4); на стеке только записи вызова владельца (ни логики, ни капсулы) —
        /// исключение; иначе (вызов из логики или тела капсулы) — без эффекта
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="operation">Операция — для текста отказа</param>
        /// <remarks>
        /// Зовут правила носителей первыми в своих операциях владельца, до поиска и записи (для баффа — наложение,
        /// снятие, отключение, О5): так «стек пуст», «проход пересчёта» и «между кадрами корневой операции» правила
        /// носителя не выводят сами. Режим не проверяет (таблица «режим × вид» — у операции). На испорченном контексте
        /// с остатком записи логики или капсулы после исключения ворота пройдут — такой контекст и его нейтральные копии
        /// выбрасывают (О-35). Повторный вызов на том же стеке даёт тот же исход.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Стек пуст и контекст испорчен (О-35); на стеке проход
        /// пересчёта (И-Р4); на стеке только запись вызова владельца</exception>
        public static void RequireOwnerOperation(this CalculationContext ctx, string operation)
        {
            if (ctx.CallStack.Count == 0)
            {
                ctx.RequireClean();
                return;
            }

            RequireNoRecalcPass(ctx, operation, null);
            if (!HasCallRecord(ctx))
                throw new InvalidOperationException(
                    $"{operation}: на стеке только запись вызова владельца — между кадрами корневой операции операция " +
                    $"недостижима либо контекст испорчен прошлым исключением (О-35). {ctx.CallTrace()}");
        }

        /// <summary>
        /// Опросить одного участника под записью вызова владельца: капсулы опрашиваемых носителей по снимку на начало
        /// (буфер уровня «стек + глубина кадров», О-92), каждая — свой корневой кадр с пустой цепочкой; источник —
        /// участник, целей нет (О-97 В3)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид опроса</param>
        /// <param name="participant">Модель участника</param>
        /// <param name="idleElapsed">Прошедшее время такта Idle ×100 секунд; иначе 0</param>
        /// <remarks>
        /// Зовут опросы хода и круга, такт Idle и граница боя (<see cref="BattleBoundaryController"/>) — после своих
        /// ворот и записи вызова владельца. Режим и ворота здесь не проверяются.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Исключения капсул и цикла кадра</exception>
        internal static void PollParticipant(CalculationContext ctx, CallKind kind, object participant, int idleElapsed)
        {
            var polled = ctx.Buffers.RentCapsules(ctx.BufferLevel());
            ctx.Participant.CollectPolled(participant, kind, polled);
            var noTargets = Array.Empty<object>();
            for (var i = 0; i < polled.Count; i++)
                FrameCycle.RunFrame(ctx, kind, polled[i], participant, noTargets, SourceChain.Empty, null,
                    LogicAuthor.None, null, idleElapsed);
        }

        /// <summary>
        /// Стек вызовов пуст — ворота корневых операций (повторный вход из логики или капсулы — исключение)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="operation">Операция — для текста отказа</param>
        /// <exception cref="InvalidOperationException">Стек вызовов не пуст</exception>
        internal static void RequireEmptyStack(CalculationContext ctx, string operation)
        {
            if (ctx.CallStack.Count != 0)
                throw new InvalidOperationException(
                    $"{operation}: стек вызовов не пуст — вызов из логики или тела капсулы (корневая операция — только " +
                    $"вне вызова) либо контекст испорчен прошлым исключением (О-35). {ctx.CallTrace()}");
        }

        /// <summary>
        /// Список участников и его элементы заданы — предпроверка корневых операций до записи вызова владельца
        /// </summary>
        /// <param name="participants">Список участников</param>
        /// <exception cref="ArgumentNullException">Список или элемент — null</exception>
        internal static void RequireParticipants(IReadOnlyList<object> participants)
        {
            if (participants == null)
                throw new ArgumentNullException(nameof(participants));
            for (var i = 0; i < participants.Count; i++)
                if (participants[i] == null)
                    throw new ArgumentNullException(nameof(participants), $"Участник №{i} — null.");
        }

        /// <summary>
        /// Ветка корневого кадра: проверки до записи владельца, копия целей (одно выделение), запись вызова владельца,
        /// кадр с пустой цепочкой, снятие записи
        /// </summary>
        private static void RootCall(CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets)
        {
            ctx.RequireClean();
            RequireCallArguments(kind, capsule, source, targets);
            CallModeRules.Require(ctx.Mode, ctx.Paused, kind);
            var copy = new object[targets.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = targets[i] ?? throw new ArgumentNullException(nameof(targets), $"Цель №{i} — null.");

            var owner = new CallEntry(kind, default, null);
            ctx.PushCall(owner);
            FrameCycle.RunFrame(ctx, kind, capsule, source, copy, SourceChain.Empty, null, LogicAuthor.None, null, 0);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Общее тело опросов (хода, круга, такта Idle) после их предпроверок: режим по таблице «режим × вид», запись
        /// вызова владельца, опрос участников по порядку (список или один участник), снятие записи
        /// </summary>
        /// <param name="ctx">Контекст расчёта — ворота «стек пуст» и «контекст чист» уже пройдены</param>
        /// <param name="kind">Вид опроса</param>
        /// <param name="participants">Участники по порядку; null — опрос одного <paramref name="participant"/></param>
        /// <param name="participant">Единственный участник при <paramref name="participants"/> = null</param>
        /// <param name="idleElapsed">Прошедшее время такта Idle ×100 секунд; иначе 0</param>
        private static void PollUnderOwner(CalculationContext ctx, CallKind kind, IReadOnlyList<object> participants,
            object participant, int idleElapsed)
        {
            CallModeRules.Require(ctx.Mode, ctx.Paused, kind);
            var owner = new CallEntry(kind, default, null);
            ctx.PushCall(owner);
            if (participants == null)
                PollParticipant(ctx, kind, participant, idleElapsed);
            else
                for (var i = 0; i < participants.Count; i++)
                    PollParticipant(ctx, kind, participants[i], idleElapsed);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Общая ветка вложенного вызова (из логики и от правил): проверки, запрет из прохода пересчёта (И-Р4), режим,
        /// запрет снятия из логики экземпляра, исполняемого на стеке (О-97 В1), запрет снятия по правилам экземпляра,
        /// чьё снятие исполняется на стеке (О-99), вызов капсулы без копии целей (элементы целей — не null, как в корне)
        /// </summary>
        private static void NestedCall(CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets, bool fromRules, LogicAuthor onBehalf)
        {
            RequireCallArguments(kind, capsule, source, targets);
            for (var i = 0; i < targets.Count; i++)
                if (targets[i] == null)
                    throw new ArgumentNullException(nameof(targets), $"Цель №{i} — null.");
            RequireNoRecalcPass(ctx, "Вложенный вызов", kind);
            CallModeRules.Require(ctx.Mode, ctx.Paused, kind);
            if (kind == CallKind.Remove && !fromRules && IsExecuting(ctx, capsule, false))
                throw new InvalidOperationException(
                    $"Снятие носителя «{capsule.CarrierId}» из логики, пока его вызов исполняется на стеке: снимите " +
                    "через клапан (запрос снятия) — снятие пройдёт в конце вызова по правилам (О-97 В1). " +
                    ctx.CallTrace());
            if (kind == CallKind.Remove && fromRules && IsExecuting(ctx, capsule, true))
                throw new InvalidOperationException(
                    $"Повторное снятие носителя «{capsule.CarrierId}» по правилам, пока его снятие исполняется на стеке: " +
                    $"логики снятия выполнились бы дважды (О-99). {ctx.CallTrace()}");
            CapsuleInvocation.Invoke(ctx, kind, capsule, source, targets, null, 0, onBehalf);
        }

        /// <summary>Аргументы вызова капсулы: вид — применение или снятие, капсула задана, источник и цели не null</summary>
        private static void RequireCallArguments(CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets)
        {
            if (kind != CallKind.Apply && kind != CallKind.Remove)
                throw new ArgumentOutOfRangeException(nameof(kind), kind,
                    "Вызов капсулы: вид — применение или снятие.");
            if (capsule.Capsule == null)
                throw new ArgumentException("Капсула не задана (default).", nameof(capsule));
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
        }

        /// <summary>
        /// Вызов носителя ссылки (тот же носитель по ссылке и тот же id) исполняется на стеке: запись капсулы или логики;
        /// при <paramref name="removalOnly"/> — только записи вида <see cref="CallKind.Remove"/> (идёт снятие носителя)
        /// </summary>
        private static bool IsExecuting(CalculationContext ctx, in CapsuleRef capsule, bool removalOnly)
        {
            var stack = ctx.CallStack;
            for (var i = 0; i < stack.Count; i++)
            {
                var entry = stack[i];
                if (entry.IsOwner)
                    continue;
                if (removalOnly && entry.Kind != CallKind.Remove)
                    continue;
                if (entry.Capsule.IsSameCarrier(capsule.Bearer, capsule.CarrierId))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Страж «на стеке нет прохода пересчёта» (И-Р4) — одно место проверки и текста отказа: проход — запись капсулы
        /// или логики вида прохода (запись владельца — не проход)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="operation">Операция — для текста отказа</param>
        /// <param name="kind">Вид вызова для текста отказа; null — без вида</param>
        /// <exception cref="InvalidOperationException">На стеке проход пересчёта</exception>
        private static void RequireNoRecalcPass(CalculationContext ctx, string operation, CallKind? kind)
        {
            var stack = ctx.CallStack;
            for (var i = 0; i < stack.Count; i++)
            {
                var entry = stack[i];
                if (entry.IsOwner || !CallWriteMatrix.IsRecalcPass(entry.Kind))
                    continue;
                var what = kind.HasValue ? $"{operation} «{kind.Value}»" : operation;
                throw new InvalidOperationException(
                    $"{what} из прохода пересчёта: пересчёт входы не меняет (И-Р4). {ctx.CallTrace()}");
            }
        }

        /// <summary>На стеке есть запись логики или капсулы (кадр или вложенный вызов исполняется)</summary>
        private static bool HasCallRecord(CalculationContext ctx)
        {
            var stack = ctx.CallStack;
            for (var i = 0; i < stack.Count; i++)
                if (!stack[i].IsOwner)
                    return true;
            return false;
        }
    }
}
