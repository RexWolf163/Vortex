using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.Examples.TurnFlow.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Controllers
{
    /// <summary>
    /// Правила очерёдности: какие пешки выбираемы, чей ход следующий и чьи пойдут за ним. Чистые функции над индексом
    /// боя: ничего не пишут.
    /// </summary>
    /// <remarks>
    /// Выбираемая — в индексе, не изгнана, готова и жива. Следующая ходящая — с наименьшим отсчётом; при равенстве —
    /// меньший номер индекса (преимущество стороны 0 принято сознательно). Отсчёт читается игровым значением ×100.
    /// </remarks>
    internal static class TurnQueueSelector
    {
        /// <summary>Пешка выбираема: не изгнана, готова и жива</summary>
        /// <param name="entry">Запись индекса</param>
        internal static bool IsSelectable(BattlePawnEntry entry) =>
            !entry.IsExiled && entry.Pawn.Lifecycle == PawnLifecycle.Ready && !entry.Pawn.IsDead();

        /// <summary>Отсчёт пешки ×100</summary>
        /// <param name="entry">Запись индекса</param>
        internal static long Countdown(BattlePawnEntry entry) =>
            entry.Pawn.GetParameter(ExampleParameterKeys.Countdown).ValueInFrame();

        /// <summary>Выбираемые пешки индекса в порядке номеров</summary>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="buffer">Буфер вызывающего; очищается</param>
        internal static void CollectSelectable(BattleIndex index, List<BattlePawnEntry> buffer)
        {
            buffer.Clear();
            foreach (var entry in index.All)
                if (IsSelectable(entry))
                    buffer.Add(entry);
        }

        /// <summary>
        /// План расстановки: первой — все выбираемые (выбираемых нет — расстановка считается сделанной); иначе —
        /// отмеченные оживлённые, которые ещё выбираемы (выбыли все — отметки просто снимаются)
        /// </summary>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="data">Состояние очереди ходов — только чтение</param>
        /// <param name="targets">Цели волны расстановки; буфер вызывающего, очищается</param>
        internal static PlacementPlan PlanPlacement(BattleIndex index, TurnFlowData data,
            List<BattlePawnEntry> targets)
        {
            targets.Clear();
            if (!data.IsCountdownSet)
            {
                CollectSelectable(index, targets);
                return targets.Count == 0 ? PlacementPlan.MarkOnly : PlacementPlan.First;
            }

            if (data.PendingCountdownSet.Count == 0)
                return PlacementPlan.None;
            foreach (var entry in data.PendingCountdownSet)
                if (IsSelectable(entry))
                    targets.Add(entry);
            return targets.Count == 0 ? PlacementPlan.DropMarks : PlacementPlan.Revived;
        }

        /// <summary>
        /// План хода времени: наименьший отсчёт больше нуля — сдвиг всех выбираемых на него; иначе — начало хода
        /// пешки с наименьшим отсчётом
        /// </summary>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="targets">Цели сдвига; буфер вызывающего, очищается</param>
        /// <param name="next">Следующая ходящая (план «начало»)</param>
        /// <param name="amount">Сумма сдвига ×100 (план «сдвиг»)</param>
        internal static AdvancePlan PlanAdvance(BattleIndex index, List<BattlePawnEntry> targets,
            out BattlePawnEntry next, out long amount)
        {
            targets.Clear();
            amount = 0;
            if (!TryPickNext(index, out next, out var countdown))
                return AdvancePlan.None;
            if (countdown <= 0)
                return AdvancePlan.Start;

            CollectSelectable(index, targets);
            amount = countdown;
            return AdvancePlan.Shift;
        }

        /// <summary>Отсчёты целей ×100 — до волны сдвига, для проверки прогресса</summary>
        /// <param name="targets">Цели</param>
        internal static long[] Countdowns(IReadOnlyList<BattlePawnEntry> targets)
        {
            var values = new long[targets.Count];
            for (var i = 0; i < values.Length; i++)
                values[i] = Countdown(targets[i]);
            return values;
        }

        /// <summary>
        /// Сдвиг дал прогресс: хотя бы у одной цели отсчёт изменился. Нет — капсула сдвига не сработала, повтор дал бы
        /// тот же сдвиг без конца
        /// </summary>
        /// <param name="targets">Цели сдвига</param>
        /// <param name="before">Их отсчёты до волны</param>
        internal static bool HasProgressed(IReadOnlyList<BattlePawnEntry> targets, long[] before)
        {
            for (var i = 0; i < before.Length; i++)
                if (Countdown(targets[i]) != before[i])
                    return true;
            return false;
        }

        /// <summary>
        /// Оживлённую пешку отметить к новой расстановке: была мёртвой и ожила, бой уже расставлял отсчёты, пешка не
        /// изгнана и ещё не отмечена
        /// </summary>
        /// <param name="previous">Прежнее положение</param>
        /// <param name="next">Новое положение</param>
        /// <param name="entry">Запись пешки; null — пешки нет в индексе</param>
        /// <param name="data">Состояние очереди ходов — только чтение</param>
        internal static bool ShouldMarkRevived(PawnPosition previous, PawnPosition next, BattlePawnEntry entry,
            TurnFlowData data) =>
            previous == PawnPosition.Dead && next != PawnPosition.Dead && data.IsCountdownSet && entry != null &&
            !entry.IsExiled && !data.PendingCountdownSet.Contains(entry);

        /// <summary>Следующая ходящая: наименьший отсчёт, при равенстве — меньший номер</summary>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="next">Запись следующей ходящей; null — выбираемых нет</param>
        /// <param name="countdown">Её отсчёт ×100</param>
        /// <returns>Выбираемые есть</returns>
        internal static bool TryPickNext(BattleIndex index, out BattlePawnEntry next, out long countdown)
        {
            next = null;
            countdown = 0;
            foreach (var entry in index.All)
            {
                if (!IsSelectable(entry))
                    continue;
                var value = Countdown(entry);
                if (next != null && (value > countdown || (value == countdown && entry.Number > next.Number)))
                    continue;
                next = entry;
                countdown = value;
            }

            return next != null;
        }

        /// <summary>Новый отсчёт пешки ×100 по формуле темпа, от игровых значений её параметров</summary>
        /// <param name="formula">Формула отсчёта из настроек боя</param>
        /// <param name="pawn">Пешка</param>
        /// <exception cref="InvalidOperationException">Формулы нет, или её ответ меньше 1</exception>
        internal static long NewCountdown(CountdownFormula formula, BasePawn pawn)
        {
            if (formula == null)
                throw new InvalidOperationException("Новый отсчёт: формула отсчёта не задана.");
            var countdown = formula.Calculate(key => pawn.GetParameter(key).ValueInFrame());
            if (countdown < 1)
                throw new InvalidOperationException(
                    $"Новый отсчёт пешки {pawn}: формула {formula.GetType().Name} дала {countdown} — меньше 1.");
            return countdown * FixedPoint.Scale;
        }

        /// <summary>
        /// Порядок следующих ходов при нынешних отсчётах, параметрах и живых: ходит наименьший отсчёт, на него сдвигаются
        /// все, походившая получает новый. Пешка, которая ещё ждёт расстановки, стоит с новым отсчётом
        /// </summary>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="data">Состояние очереди ходов — только чтение</param>
        /// <param name="formula">Формула отсчёта из настроек боя</param>
        /// <param name="count">Сколько ходов, от 0</param>
        /// <returns>Пешки по порядку ходов; выбираемых нет — пусто</returns>
        /// <exception cref="InvalidOperationException">Формулы нет, или её ответ меньше 1</exception>
        internal static ExamplePawn[] Forecast(BattleIndex index, TurnFlowData data, CountdownFormula formula, int count)
        {
            var queue = new List<BattlePawnEntry>();
            CollectSelectable(index, queue);
            if (queue.Count == 0)
                return new ExamplePawn[0];

            var renewed = new long[queue.Count];
            var countdowns = new long[queue.Count];
            for (var i = 0; i < queue.Count; i++)
            {
                renewed[i] = NewCountdown(formula, queue[i].Pawn);
                countdowns[i] = data.IsCountdownSet && !data.PendingCountdownSet.Contains(queue[i])
                    ? Countdown(queue[i])
                    : renewed[i];
            }

            var turns = new ExamplePawn[count];
            for (var turn = 0; turn < count; turn++)
            {
                var next = 0;
                for (var i = 1; i < countdowns.Length; i++)
                    if (countdowns[i] < countdowns[next])
                        next = i;
                var amount = Math.Max(countdowns[next], 0);
                for (var i = 0; i < countdowns.Length; i++)
                    countdowns[i] -= amount;
                countdowns[next] = renewed[next];
                turns[turn] = queue[next].Pawn;
            }

            return turns;
        }
    }

    /// <summary>План расстановки отсчётов на шаге</summary>
    internal enum PlacementPlan
    {
        /// <summary>Расставлять нечего</summary>
        None = 0,

        /// <summary>Первая расстановка без целей — только признак «сделана»</summary>
        MarkOnly = 1,

        /// <summary>Первая расстановка — все выбираемые</summary>
        First = 2,

        /// <summary>Расстановка отмеченных оживлённых</summary>
        Revived = 3,

        /// <summary>Отмеченные выбыли — только снять отметки</summary>
        DropMarks = 4
    }

    /// <summary>План хода времени на шаге</summary>
    internal enum AdvancePlan
    {
        /// <summary>Выбираемых нет</summary>
        None = 0,

        /// <summary>Сдвиг времени всех выбираемых</summary>
        Shift = 1,

        /// <summary>Начало хода пешки с наименьшим отсчётом</summary>
        Start = 2
    }
}
