using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции записи отчёта действия (И-О1): факт вида по таблице уровней, факт правил без автора и с явным автором
    /// (из тела капсулы, запрос №22), доменный факт по
    /// ключу (ключ без уровня — исключение до порога), факт броска; порог сбора — до построения факта (отклонение
    /// О-24); сквозной номер собранных фактов; выдача отчёта владельцу с пометкой «неполный» после исключения.
    /// </summary>
    /// <remarks>
    /// Автора и ключ логики публичные записи берут с вершины стека вызовов — подделать их нельзя; факт правил пишется
    /// без автора, а с явным автором — только не из логики (вершина стека — не запись логики). Кадр факта — текущий кадр или null (факт вне кадра). Виды фактов баффов
    /// (<see cref="FactKind.BuffApplied"/> и др.) пишут только правила баффов; логике потребителя — доменный факт по
    /// ключу. Расчёт отчёт не читает (И-Р9) — выдача только владельцу после действия. Вывода в лог здесь нет —
    /// <see cref="ReportLogOutput"/>. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class ReportController
    {
        /// <summary>
        /// Записать факт вида от текущего вызова: автор и ключ логики — с вершины стека вызовов. Факт подробнее порога
        /// сбора не собирается
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид факта; не доменный и не бросок (у них свои операции)</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <remarks>
        /// Только внутри вызова; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="ArgumentException">Вид — доменный факт или бросок</exception>
        /// <exception cref="InvalidOperationException">Текущего вызова нет</exception>
        public static void AddFact(this CalculationContext ctx, FactKind kind, object source, object target,
            string carrierId, string presetId)
        {
            var top = ctx.TopCall();
            ctx.AddFact(kind, top.Author, top.Logic?.Key, source, target, carrierId, presetId);
        }

        /// <summary>
        /// Записать факт правил (без автора и ключа логики) — правила баффов вне решения логики, например клапан,
        /// открытый обнулением силы. Факт подробнее порога сбора не собирается
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид факта; не доменный, не бросок и не вид механизма кадра (постановка и отмена
        /// отложенного вызова), не вид механизма капсулы (пропуск реакции по цепочке)</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <exception cref="ArgumentException">Вид — доменный факт, бросок, постановка или отмена отложенного вызова,
        /// пропуск реакции по цепочке</exception>
        public static void AddRulesFact(this CalculationContext ctx, FactKind kind, object source, object target,
            string carrierId, string presetId)
        {
            if (kind == FactKind.DeferredQueued || kind == FactKind.ReactionSkipped ||
                kind == FactKind.DeferredCancelled)
                throw new ArgumentException($"Факт «{kind}» пишет только механизм кадра.", nameof(kind));
            ctx.AddFact(kind, LogicAuthor.None, null, source, target, carrierId, presetId);
        }

        /// <summary>
        /// Записать факт правил носителя с явным автором события — из тела капсулы (шаги правил до и после вызова
        /// логик), не из логики: снятие по клапану (<see cref="FactKind.BuffExpired"/>, автор — открывший клапан),
        /// отмена вызова снятого раньше экземпляра (<see cref="FactKind.DeferredCancelled"/>). Факт подробнее порога
        /// сбора не собирается
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид факта; не доменный, не бросок, не постановка отложенного вызова и не пропуск реакции
        /// по цепочке</param>
        /// <param name="author">Автор события; <see cref="LogicAuthor.None"/> — правила</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <remarks>
        /// Вершина стека вызовов — не запись логики (тело капсулы или правила вне вызова): логика пишет факты от
        /// своего имени (<see cref="AddFact(CalculationContext,FactKind,object,object,string,string)"/>) и чужого автора
        /// указать не может. Прежняя операция без автора (<see cref="AddRulesFact(CalculationContext,FactKind,object,object,string,string)"/>)
        /// остаётся для правил, которые зовутся и из логики (запись силы).
        /// </remarks>
        /// <exception cref="ArgumentException">Вид — доменный факт, бросок, постановка отложенного вызова, пропуск
        /// реакции по цепочке</exception>
        /// <exception cref="InvalidOperationException">Вершина стека вызовов — запись логики</exception>
        public static void AddRulesFact(this CalculationContext ctx, FactKind kind, LogicAuthor author, object source,
            object target, string carrierId, string presetId)
        {
            if (kind == FactKind.DeferredQueued || kind == FactKind.ReactionSkipped)
                throw new ArgumentException($"Факт «{kind}» пишет только механизм кадра или капсулы.", nameof(kind));
            if (ctx.CallStack.Count != 0 && ctx.TopCall().IsLogic)
                throw new InvalidOperationException(
                    $"Факт правил «{kind}» с автором: вершина стека — запись логики (логика пишет факты от своего имени).");
            ctx.AddFact(kind, author, null, source, target, carrierId, presetId);
        }

        /// <summary>
        /// Записать факт вида с явными автором и ключом логики — для фактов ядра (механизм кадра, механизм капсулы,
        /// правила). Факт подробнее порога сбора не собирается
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид факта; не доменный и не бросок</param>
        /// <param name="author">Автор события; <see cref="LogicAuthor.None"/> — владелец или правила</param>
        /// <param name="logicKey">Ключ импорта логики; null — нет</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <exception cref="ArgumentException">Вид — доменный факт или бросок</exception>
        internal static void AddFact(this CalculationContext ctx, FactKind kind, LogicAuthor author, string logicKey,
            object source, object target, string carrierId, string presetId)
        {
            if (kind == FactKind.DomainFact || kind == FactKind.ChanceRoll)
                throw new ArgumentException($"Факт «{kind}» пишется своей операцией.", nameof(kind));
            var level = ctx.Levels.LevelOf(kind);
            if (!IsCollected(ctx, level))
                return;
            Append(ctx, new Fact(ctx.Report.NextNumber, ctx.Current, kind, level, author, logicKey, source, target,
                carrierId, presetId, default, null));
        }

        /// <summary>
        /// Записать доменный факт субпакета по ключу от текущего вызова (автор и ключ логики — с вершины стека).
        /// Уровень — по таблице доменных ключей; ключ без уровня — исключение до проверки порога (ТЗ 1.1)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="domainKey">Доменный ключ</param>
        /// <param name="source">Источник</param>
        /// <param name="target">Цель</param>
        /// <param name="carrierId">Id носителя логики</param>
        /// <param name="presetId">Id пресета</param>
        /// <remarks>
        /// Только внутри вызова; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="ArgumentException">Пустой ключ</exception>
        /// <exception cref="KeyNotFoundException">Ключ без уровня в настройках ядра</exception>
        /// <exception cref="InvalidOperationException">Текущего вызова нет</exception>
        public static void AddDomainFact(this CalculationContext ctx, string domainKey, object source, object target,
            string carrierId, string presetId)
        {
            if (string.IsNullOrEmpty(domainKey))
                throw new ArgumentException("Доменный ключ не задан.", nameof(domainKey));
            var level = ctx.Levels.LevelOfDomain(domainKey);
            var top = ctx.TopCall();
            if (!IsCollected(ctx, level))
                return;
            Append(ctx, new Fact(ctx.Report.NextNumber, ctx.Current, FactKind.DomainFact, level, top.Author,
                top.Logic?.Key, source, target, carrierId, presetId, default, domainKey));
        }

        /// <summary>
        /// Записать факт броска шанса от текущего вызова (бросок — только в кадре)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="roll">Бросок</param>
        /// <exception cref="InvalidOperationException">Кадра нет или текущего вызова нет</exception>
        internal static void AddRollFact(this CalculationContext ctx, in RollResult roll)
        {
            var frame = ctx.Current;
            if (frame == null)
                throw new InvalidOperationException("Факт броска шанса вне кадра.");
            var top = ctx.TopCall();
            var level = ctx.Levels.LevelOf(FactKind.ChanceRoll);
            if (!IsCollected(ctx, level))
                return;
            Append(ctx, new Fact(ctx.Report.NextNumber, frame, FactKind.ChanceRoll, level, top.Author,
                top.Logic?.Key, null, null, top.CarrierId, null, roll, null));
        }

        /// <summary>
        /// Забрать отчёт действия. Если контекст испорчен исключением — отчёт помечается неполным. Зовёт только
        /// владелец после действия: расчёт отчёт не читает (И-Р9, контракт)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <returns>Отчёт действия</returns>
        /// <remarks>
        /// Забирать после действия: вызов во время действия (стек вызовов не пуст) помечает отчёт неполным — так же,
        /// как после исключения (О-35).
        /// </remarks>
        public static CalculationReport TakeReport(this CalculationContext ctx)
        {
            if (ctx.IsCorrupted)
                ctx.Report.MarkIncomplete();
            return ctx.Report;
        }

        /// <summary>Факт уровня собирается: уровень не подробнее порога сбора контекста — одно место правила</summary>
        private static bool IsCollected(CalculationContext ctx, FactLevel level) => level <= ctx.CollectThreshold;

        private static void Append(CalculationContext ctx, in Fact fact) => ctx.Report.Facts.Add(fact);
    }
}
