using System;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Матрица записи «вид обращения × право» (ТЗ 1.1, И-Л2; отклонения О-22, О-48): вклады, коррекции, свои
    /// метаданные и запрос снятия, сила, отложенные вызовы, модификатор своего прохода, бросок шанса; предикат «вид —
    /// проход пересчёта» (<see cref="IsRecalcPass"/>) — одно место для ядра и баффов. Одна таблица для ядра и баффов;
    /// чистые функции на <c>switch</c>, без статических массивов. Проверки <c>Require…</c> смотрят вершину стека вызовов
    /// контекста.
    /// </summary>
    /// <remarks>
    /// Режим системы здесь не учитывается: запрет отложенных вызовов в Idle — таблица «режим × вид»
    /// (<see cref="CallModeRules"/>), одно место проверки. Таблицы режимов и записи чего-либо здесь нет. Ядро
    /// однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class CallWriteMatrix
    {
        /// <summary>
        /// Вид — проход пересчёта (строка матрицы «пересчёт»: аддитивный и мультипликативный проходы). Единственный
        /// предикат «проход пересчёта» для ядра и баффов: механизм капсулы, ворота стека, таблица режимов, тело капсулы
        /// баффа зовут его
        /// </summary>
        /// <param name="kind">Вид обращения</param>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool IsRecalcPass(CallKind kind) => Row(kind) == RowKind.Recalc;

        /// <summary>Вид допускает вклады: разовые моменты, граница боя, такт Idle, trigger</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsContributions(CallKind kind) => Row(kind) == RowKind.Moment;

        /// <summary>Вид допускает коррекции накопителей: только update</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsCorrections(CallKind kind) => Row(kind) == RowKind.Update;

        /// <summary>Вид допускает запись своих метаданных и запрос снятия: все, кроме проходов пересчёта</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsOwnState(CallKind kind) => !IsRecalcPass(kind);

        /// <summary>Вид допускает запись силы: разовые моменты, граница боя, такт Idle, trigger</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsPower(CallKind kind) => Row(kind) == RowKind.Moment;

        /// <summary>
        /// Вид допускает постановку отложенных вызовов: все, кроме проходов пересчёта. Запрет в Idle — таблица режимов
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsDeferred(CallKind kind) => !IsRecalcPass(kind);

        /// <summary>Вид допускает модификатор прохода пересчёта: только проходы пересчёта (свой проход)</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsPassModifier(CallKind kind) => IsRecalcPass(kind);

        /// <summary>Вид допускает бросок шанса: все, кроме проходов пересчёта (пересчёт входы не меняет, И-Р4)</summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsRoll(CallKind kind) => !IsRecalcPass(kind);

        /// <summary>
        /// Вид допускает отметку участника на пересчёт: все, кроме проходов пересчёта (пересчёт входы не меняет, И-Р4).
        /// Проверку по вершине стека делает сама отметка (<see cref="CalculationContextController.MarkRecalc"/>; пустой
        /// стек там — исключение, владелец идёт через <see cref="CalculationRunController.RequestRecalc"/>)
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный вид</exception>
        public static bool AllowsMarkRecalc(CallKind kind) => !IsRecalcPass(kind);

        /// <summary>Текущий вызов допускает вклады</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequireContributions(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "вклады");
            if (!AllowsContributions(kind))
                throw Denied(ctx, kind, "вклады");
        }

        /// <summary>Текущий вызов допускает коррекции</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequireCorrections(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "коррекции");
            if (!AllowsCorrections(kind))
                throw Denied(ctx, kind, "коррекции");
        }

        /// <summary>Текущий вызов допускает запись своих метаданных и запрос снятия</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequireOwnState(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "свои метаданные и запрос снятия");
            if (!AllowsOwnState(kind))
                throw Denied(ctx, kind, "свои метаданные и запрос снятия");
        }

        /// <summary>Текущий вызов допускает запись силы</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequirePower(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "сила");
            if (!AllowsPower(kind))
                throw Denied(ctx, kind, "сила");
        }

        /// <summary>Текущий вызов допускает отложенные вызовы (режим проверяет таблица режимов)</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequireDeferred(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "отложенные вызовы");
            if (!AllowsDeferred(kind))
                throw Denied(ctx, kind, "отложенные вызовы");
        }

        /// <summary>Текущий вызов допускает модификатор прохода пересчёта</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequirePassModifier(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "модификатор прохода");
            if (!AllowsPassModifier(kind))
                throw Denied(ctx, kind, "модификатор прохода");
        }

        /// <summary>Текущий вызов допускает бросок шанса</summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст или вид не допускает права</exception>
        public static void RequireRoll(CalculationContext ctx)
        {
            var kind = TopKind(ctx, "бросок шанса");
            if (!AllowsRoll(kind))
                throw Denied(ctx, kind, "бросок шанса");
        }

        private enum RowKind
        {
            Moment,
            Update,
            Recalc
        }

        private static RowKind Row(CallKind kind) => kind switch
        {
            CallKind.Apply => RowKind.Moment,
            CallKind.Remove => RowKind.Moment,
            CallKind.TurnStart => RowKind.Moment,
            CallKind.TurnEnd => RowKind.Moment,
            CallKind.RoundStart => RowKind.Moment,
            CallKind.RoundEnd => RowKind.Moment,
            CallKind.BattleEnter => RowKind.Moment,
            CallKind.BattleExit => RowKind.Moment,
            CallKind.IdleTick => RowKind.Moment,
            CallKind.Trigger => RowKind.Moment,
            CallKind.Update => RowKind.Update,
            CallKind.RecalcAdditive => RowKind.Recalc,
            CallKind.RecalcMultiplicative => RowKind.Recalc,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид обращения.")
        };

        private static CallKind TopKind(CalculationContext ctx, string right)
        {
            if (ctx.CallStack.Count == 0)
                throw new InvalidOperationException(
                    $"Право «{right}»: текущего вызова нет — стек вызовов контекста пуст. {ctx.CallTrace()}");
            return ctx.TopCall().Kind;
        }

        private static InvalidOperationException Denied(CalculationContext ctx, CallKind kind, string right) =>
            new($"Вид обращения «{kind}» не допускает право «{right}» (матрица записи, И-Л2). {ctx.CallTrace()}");
    }
}
