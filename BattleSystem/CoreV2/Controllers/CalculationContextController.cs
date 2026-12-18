using System;
using System.Text;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции записи контекста расчёта: создание с рабочими копиями настроек, смена режима действия на границе боя,
    /// стек вызовов (положить с проверкой предела глубины, снять с ожидаемым видом, вершина), уровень заимствования
    /// буферов, открытие и закрытие кадра (<see cref="EnterFrame"/>, <see cref="LeaveFrame"/>: глубина, текущий кадр,
    /// корневые и дочерние кадры), отметка участника на пересчёт и сброс отметок, бросок шанса из генератора контекста,
    /// проверка «контекст чист» корневой операции, выдача дерева кадров владельцу.
    /// </summary>
    /// <remarks>
    /// Цикла кадра (порядка шагов) здесь нет — <c>FrameCycle</c>; опроса — <see cref="CalculationRunController"/>;
    /// сверки вида в механизме капсулы — <see cref="CapsuleMechanism"/>. Предохранитель глубины (О-61, О-67) — длина
    /// стека вызовов плюс глубина кадров против предела (О-92): его проверяют и <see cref="PushCall"/>, и
    /// <see cref="EnterFrame"/>.
    /// Стек вызовов кладут и снимают только операции ядра; восстановления через <c>try/finally</c> нет — после
    /// исключения контекст испорчен (отклонение О-35). Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class CalculationContextController
    {
        /// <summary>
        /// Создать контекст расчёта одного действия. Режим и пауза снимаются с режима системы на момент создания
        /// </summary>
        /// <param name="participant">Участник расчёта — правила носителей логик</param>
        /// <param name="state">Режим системы владельца</param>
        /// <param name="seed">Зерно генератора случайности; ноль допустим</param>
        /// <param name="collectThreshold">Порог сбора фактов</param>
        /// <param name="actionTag">Метка действия владельца для отчёта; null допустим</param>
        /// <param name="order">Рабочая копия порядка проходов (<see cref="BattleCoreSettingsController"/>)</param>
        /// <param name="levels">Рабочая копия уровней фактов (<see cref="BattleCoreSettingsController"/>)</param>
        /// <param name="maxCallDepth">Предел глубины стека вызовов (<see cref="BattleCoreSettings.MaxCallDepth"/>)</param>
        /// <exception cref="ArgumentNullException">Участник, режим, порядок или уровни — null</exception>
        /// <exception cref="InvalidOperationException">Режим Сохранение — расчёт недопустим</exception>
        /// <exception cref="ArgumentOutOfRangeException">Порог сбора не определён; предел глубины вне диапазона
        /// 1…<see cref="BattleCoreSettings.MaxCallDepthLimit"/></exception>
        public static CalculationContext Create(ICalculationParticipant participant, SystemState state, ulong seed,
            FactLevel collectThreshold, object actionTag, ModifierOrder order, ReportLevels levels, int maxCallDepth)
        {
            if (participant == null)
                throw new ArgumentNullException(nameof(participant));
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (order == null)
                throw new ArgumentNullException(nameof(order));
            if (levels == null)
                throw new ArgumentNullException(nameof(levels));
            if (state.Mode == SystemMode.Saving)
                throw new InvalidOperationException("Расчёт действия недопустим в режиме Сохранение.");
            if (!ReportLevels.IsKnownLevel(collectThreshold))
                throw new ArgumentOutOfRangeException(nameof(collectThreshold), collectThreshold,
                    "Неизвестный порог сбора фактов.");
            if (!BattleCoreSettings.IsValidMaxCallDepth(maxCallDepth))
                throw new ArgumentOutOfRangeException(nameof(maxCallDepth), maxCallDepth,
                    $"Предел глубины вызовов должен быть от 1 до {BattleCoreSettings.MaxCallDepthLimit}.");
            return new CalculationContext(participant, state.Mode, state.Paused, seed, collectThreshold, actionTag,
                order, levels, maxCallDepth);
        }

        /// <summary>
        /// Записать режим действия контекста на переходе Idle ↔ Бой. Зовёт только операция границы боя
        /// (<see cref="BattleBoundaryController"/>) вместе с записью режима системы
        /// (<see cref="SystemStateController.SetBattleBoundaryMode"/>)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="mode">Новый режим действия</param>
        internal static void SetBattleBoundaryMode(this CalculationContext ctx, SystemMode mode) => ctx.Mode = mode;

        /// <summary>
        /// Положить запись вызова на стек — вложенный вызов или вызов кадра. Длина стека вызовов плюс глубина кадров не
        /// больше предела (предохранитель от непредусмотренного цикла, О-61, О-92)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="entry">Запись вызова</param>
        /// <exception cref="InvalidOperationException">Предел глубины вызовов достигнут</exception>
        internal static void PushCall(this CalculationContext ctx, in CallEntry entry)
        {
            if (ctx.BufferLevel() >= ctx.MaxCallDepth)
                throw new InvalidOperationException(
                    $"Предохранитель глубины: стек вызовов и кадры достигли предела {ctx.MaxCallDepth} — вызов " +
                    $"«{entry.Kind}» носителя «{entry.CarrierId}», слот «{entry.Logic?.SlotId}» (непредусмотренный " +
                    $"цикл реакций). {ctx.CallTrace()}");
            ctx.CallStack.Add(entry);
        }

        /// <summary>
        /// Уровень заимствования буферов и мера предохранителя глубины: длина стека вызовов плюс глубина кадров (О-92)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        internal static int BufferLevel(this CalculationContext ctx) => ctx.CallStack.Count + ctx.Depth;

        /// <summary>
        /// Открыть кадр: проверка предела глубины, глубина кадров +1, кадр становится текущим; корневой кадр (без
        /// кадра-причины) — в конец корневых кадров действия, дочерний — в конец дочерних кадров своей причины.
        /// Единственный писатель глубины, текущего кадра, корневых и дочерних кадров; зовёт только цикл кадра
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="frame">Новый кадр</param>
        /// <exception cref="InvalidOperationException">Предел глубины вызовов достигнут (О-61, О-92); кадр-причина
        /// дочернего кадра — не текущий кадр</exception>
        internal static void EnterFrame(this CalculationContext ctx, ReactionFrame frame)
        {
            if (ctx.BufferLevel() >= ctx.MaxCallDepth)
                throw new InvalidOperationException(
                    $"Предохранитель глубины: стек вызовов и кадры достигли предела {ctx.MaxCallDepth} — кадр " +
                    $"«{frame.Kind}» автора «{frame.Author}» (непредусмотренный цикл реакций). {ctx.CallTrace()}");
            if (!ReferenceEquals(frame.Cause, ctx.Current))
                throw new InvalidOperationException(
                    $"Открытие кадра «{frame.Kind}»: кадр-причина не совпадает с текущим кадром.");
            ctx.Depth++;
            if (frame.Cause == null)
                ctx.Roots.Add(frame);
            else
                frame.Cause.Children.Add(frame);
            ctx.Current = frame;
        }

        /// <summary>
        /// Закрыть кадр после последствий: глубина кадров −1, текущим становится кадр-причина (у корневого — вне кадра)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="frame">Закрываемый кадр — текущий</param>
        /// <exception cref="InvalidOperationException">Закрываемый кадр — не текущий</exception>
        internal static void LeaveFrame(this CalculationContext ctx, ReactionFrame frame)
        {
            if (!ReferenceEquals(ctx.Current, frame) || ctx.Depth == 0)
                throw new InvalidOperationException($"Закрытие кадра «{frame.Kind}»: кадр не текущий.");
            ctx.Depth--;
            ctx.Current = frame.Cause;
        }

        /// <summary>
        /// Сбросить отметки участников на пересчёт — после пересчёта отмеченных на закрытии кадра
        /// </summary>
        /// <param name="ctx">Контекст</param>
        internal static void ClearMarks(this CalculationContext ctx) => ctx.DirtyParticipants.Clear();

        /// <summary>
        /// Снять запись вызова с вершины стека — ту, что положил вызывающий: вершина сверяется с ожидаемой записью
        /// целиком (<see cref="CallEntry.Matches"/>: вид, капсула, носитель, id носителя, логика)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="expected">Ожидаемая запись вершины — положенная этим же вызывающим</param>
        /// <exception cref="InvalidOperationException">Стек пуст или вершина — не ожидаемая запись</exception>
        internal static void PopCall(this CalculationContext ctx, in CallEntry expected)
        {
            var top = ctx.TopCall();
            if (!top.Matches(expected))
                throw new InvalidOperationException(
                    $"Стек вызовов: на вершине не ожидаемая запись «{expected.Kind}» (носитель «{expected.CarrierId}», " +
                    $"слот «{expected.Logic?.SlotId}»). {ctx.CallTrace()}");
            ctx.CallStack.RemoveAt(ctx.CallStack.Count - 1);
        }

        /// <summary>
        /// Запись текущего вызова — вершина стека
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <exception cref="InvalidOperationException">Стек пуст</exception>
        internal static CallEntry TopCall(this CalculationContext ctx)
        {
            var stack = ctx.CallStack;
            if (stack.Count == 0)
                throw new InvalidOperationException(
                    $"Текущего вызова нет: стек вызовов контекста пуст. {ctx.CallTrace()}");
            return stack[stack.Count - 1];
        }

        /// <summary>
        /// Отметить участника на пересчёт (И-Б4); повтор — без эффекта (сравнение по ссылке). Только внутри вызова
        /// (стек вызовов не пуст): отметку пересчитает закрытие кадра. При пустом стеке — исключение: вне вызова
        /// закрытия кадра нет, отметка пережила бы действие; владелец и правила вне вызова идут через
        /// <see cref="CalculationRunController.RequestRecalc"/> (решение «отметить или пересчитать сейчас», О-87, О-98
        /// К5). В проходах пересчёта — исключение: пересчёт входы не меняет (И-Р4)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="participant">Модель участника</param>
        /// <remarks>
        /// Зовут тело капсулы (правила носителя: наложение, снятие, «действует» группы), логики и закрытие кадра
        /// (производное с изменённой базой).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Участник — null</exception>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст (используйте
        /// <see cref="CalculationRunController.RequestRecalc"/>); текущий вызов — проход пересчёта</exception>
        public static void MarkRecalc(this CalculationContext ctx, object participant)
        {
            if (participant == null)
                throw new ArgumentNullException(nameof(participant));
            var stack = ctx.CallStack;
            if (stack.Count == 0)
                throw new InvalidOperationException(
                    "Отметка на пересчёт вне вызова (стек вызовов пуст): закрытия кадра нет — используйте RequestRecalc. " +
                    ctx.CallTrace());
            var kind = ctx.TopCall().Kind;
            if (!CallWriteMatrix.AllowsMarkRecalc(kind))
                throw new InvalidOperationException(
                    $"Отметка на пересчёт в «{kind}»: пересчёт входы не меняет (И-Р4). {ctx.CallTrace()}");

            if (!ctx.IsMarked(participant))
                ctx.DirtyParticipants.Add(participant);
        }

        /// <summary>
        /// Бросок шанса из генератора контекста (И-Р6): ровно одно значение генератора на бросок; успех — выпавшее
        /// меньше шанса. Пишет факт броска
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="chance">Шанс в процентах ×100, от 0 до <see cref="RollResult.MaxChance"/></param>
        /// <returns>Записанный бросок</returns>
        /// <remarks>
        /// Только внутри вызова и кадра; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="InvalidOperationException">Текущий вызов не допускает броска или кадра нет</exception>
        /// <exception cref="ArgumentOutOfRangeException">Шанс вне диапазона</exception>
        public static RollResult Roll(this CalculationContext ctx, int chance)
        {
            CallWriteMatrix.RequireRoll(ctx);
            if (!RollResult.IsValidChance(chance))
                throw new ArgumentOutOfRangeException(nameof(chance), chance, "Шанс вне диапазона 0…100 %.");
            if (ctx.Current == null)
                throw new InvalidOperationException("Бросок шанса вне кадра.");
            var value = (int)SplitMix64.NextBelow(ref ctx.RandomStateRef, RollResult.MaxChance);
            var roll = new RollResult(chance, value, value < chance);
            ctx.AddRollFact(roll);
            return roll;
        }

        /// <summary>
        /// Контекст чист (<see cref="CalculationContext.IsCorrupted"/> ложно): глубина 0, стек вызовов пуст, лист
        /// пересчёта закрыт. Зовут корневые операции владельца и ворота операций владельца при пустом стеке
        /// (<see cref="CalculationRunController.RequireOwnerOperation"/>)
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <exception cref="InvalidOperationException">Контекст испорчен прошлым исключением (О-35)</exception>
        internal static void RequireClean(this CalculationContext ctx)
        {
            if (ctx.IsCorrupted)
                throw new InvalidOperationException(
                    "Контекст расчёта испорчен прошлым исключением — его и нейтральные копии нужно выбросить.");
        }

        /// <summary>
        /// Логическая трассировка стека вызовов для текста отказа (О-102): путь записей от корня к вершине через
        /// « → » — у каждой записи класс (владелец, капсула, логика — только предикатами <see cref="CallEntry"/>) и вид;
        /// у капсулы и логики — носитель и id носителя; у логики — id слота и ключ логики, если задан; у капсулы — автор
        /// «от имени», если задан (О-109); в конце —
        /// глубина кадров. Пример: «стек: владелец(Apply) → капсула(Apply, X#id) → логика(Update, X#id/слот s, ключ k)
        /// [кадров: 2]»
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <returns>Строка трассировки; пустой стек — «стек: пуст»</returns>
        /// <remarks>
        /// Зовут только пути отказа операций ядра, решающих по стеку, — после решения бросить, при построении текста
        /// исключения: на горячем пути строка не собирается. Состояние не меняет; на испорченном контексте показывает
        /// остаток записей (это и есть диагностика, О-35).
        /// </remarks>
        internal static string CallTrace(this CalculationContext ctx)
        {
            var stack = ctx.CallStack;
            var sb = new StringBuilder("стек: ");
            if (stack.Count == 0)
                sb.Append("пуст");
            for (var i = 0; i < stack.Count; i++)
            {
                var entry = stack[i];
                if (i > 0)
                    sb.Append(" → ");
                if (entry.IsOwner)
                {
                    sb.Append("владелец(").Append(entry.Kind).Append(')');
                    continue;
                }

                sb.Append(entry.IsLogic ? "логика(" : "капсула(").Append(entry.Kind).Append(", ")
                    .Append(TraceBearer(entry.Capsule.Bearer)).Append('#').Append(entry.CarrierId ?? "—");
                if (entry.IsLogic)
                {
                    sb.Append("/слот ").Append(entry.Logic.SlotId);
                    if (!string.IsNullOrEmpty(entry.Logic.Key))
                        sb.Append(", ключ ").Append(entry.Logic.Key);
                }
                else if (!entry.OnBehalf.IsNone)
                {
                    sb.Append(", от имени ").Append(entry.OnBehalf.CarrierId).Append("/слот ")
                        .Append(entry.OnBehalf.SlotId);
                }

                sb.Append(')');
            }

            return sb.Append(" [кадров: ").Append(ctx.Depth).Append(']').ToString();
        }

        /// <summary>Носитель кратко: свой текст, а без него (текст по умолчанию — полное имя типа) — имя типа</summary>
        private static string TraceBearer(object bearer)
        {
            if (bearer == null)
                return "—";
            var type = bearer.GetType();
            var text = bearer.ToString();
            return text == type.FullName ? type.Name : text;
        }

        /// <summary>
        /// Число корневых кадров действия — чтение дерева владельцем после действия
        /// </summary>
        /// <param name="ctx">Контекст</param>
        public static int RootCount(this CalculationContext ctx) => ctx.Roots.Count;

        /// <summary>
        /// Корневой кадр действия по порядку открытия — чтение дерева владельцем после действия
        /// </summary>
        /// <param name="ctx">Контекст</param>
        /// <param name="index">Номер от 0</param>
        public static ReactionFrame GetRoot(this CalculationContext ctx, int index) => ctx.Roots[index];
    }
}
