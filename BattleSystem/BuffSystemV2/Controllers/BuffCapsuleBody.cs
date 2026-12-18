using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Abstractions;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Controllers;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Тело капсулы описания баффа — шаги правил О5 вокруг механизма капсулы (ТЗ 1.1 «Капсула», 1.2, 2.4, 2.5, 2.6;
    /// отклонения О-54, О-62, О-89…О-101): сверка типов входа (<see cref="CapsuleMechanism.Admit{TState,TSource}"/>) →
    /// применение на новом (стэкинг по каждой цели, вытеснение, создание) или поиск экземпляра → снятие / выход из боя /
    /// отключённый / индикация на входе в бой → вызов логик (<see cref="CapsuleMechanism.Run{TState,TSource}"/>) → шаги
    /// после вызова («действует» группы, клапан → снятие правилами).
    /// </summary>
    /// <remarks>
    /// Делегат капсулы создаётся один раз на описание (<see cref="Create"/>); построенное описание тело читает при
    /// вызове. Механизма О4, стека и режима здесь нет: стек и режим проверяют операции ядра, решения стэкинга —
    /// <see cref="BuffStackingRules"/>, «действует» — <see cref="BuffActivityController"/>, клапан —
    /// <see cref="BuffValveController"/>. Индекс набора через вложенный вызов не держится: экземпляр ищется по id до
    /// вызова логик и повторно после (О-96 Б8-6). Факт события пишет решающий шаг после возврата вложенного вызова и
    /// повторного поиска (О-97 В6): тело снятия факта не пишет. Вложенные вызовы тела — через диспетчер
    /// <see cref="CalculationRunController.Call"/> (на вершине — запись капсулы: ветка от правил, О-101). Наложение того
    /// же пресета из логик снятия вытесняемого — исключение ядра до факта: вытеснение во вложенном наложении снимает
    /// экземпляр, чьё снятие уже исполняется на стеке (О-99). Проходы пересчёта
    /// (<see cref="CallWriteMatrix.IsRecalcPass"/>) — только сверка типов, поиск и вызов логик (матрица записи
    /// запрещает отметку пересчёта в проходе). «Вне боя» — по <see cref="CallModeRules.IsOutOfBattle"/>. Источник
    /// слотов — <see cref="BuffSlotSource"/>. Отката через <c>try/finally</c> нет: исключение портит контекст (О-35).
    /// Ядро однопоточно: операции не потокобезопасны (О-56).
    /// </remarks>
    internal static class BuffCapsuleBody
    {
        /// <summary>
        /// Создать капсулу описания — одно выделение на описание (захват описания)
        /// </summary>
        /// <param name="def">Описание баффа (одиночная запись)</param>
        /// <remarks>Зовёт <see cref="BuffOwnerController.GetBuilt"/> перед построением описания.</remarks>
        internal static Capsule Create(BuffDefinition def) => (in CapsuleCall call) => Invoke(def, in call);

        /// <summary>Тело капсулы на одно обращение</summary>
        private static void Invoke(BuffDefinition def, in CapsuleCall call)
        {
            if (!CapsuleMechanism.Admit<BuffLogicState, BuffSlotSource>(in call, new BuffSlotSource(def, null)))
                return;
            var kind = call.Kind;
            if (kind == CallKind.Apply && call.CarrierId == null)
            {
                ApplyNew(def, in call);
                return;
            }

            var ctx = call.Context;
            var carrier = RequireCarrier(call.Bearer);
            var id = call.CarrierId;
            var instance = Find(carrier, id);
            if (instance == null)
            {
                ctx.AddRulesFact(FactKind.DeferredCancelled, LogicAuthor.None, call.Source, carrier, id,
                    def.GuidPreset);
                return;
            }

            var built = BuffInstanceController.RequireBound(instance);
            var self = new CapsuleRef(built.Capsule, carrier, id);
            if (CallWriteMatrix.IsRecalcPass(kind))
            {
                CapsuleMechanism.Run<BuffLogicState, BuffSlotSource>(in call, in self,
                    new BuffSlotSource(def, instance));
                return;
            }

            if (kind == CallKind.Remove)
            {
                Remove(def, in call, in self, carrier, instance);
                return;
            }

            if (kind == CallKind.BattleExit && (def.OutOfBattle == null || def.OutOfBattle.DefersApplyEffects))
            {
                RemoveByRules(ctx, in self);
                if (Find(carrier, id) == null)
                    ctx.AddRulesFact(FactKind.BuffRemoved, call.Source, carrier, id, def.GuidPreset);
                return;
            }

            if (instance.Disabled)
                return;
            // реакция update — только действующего на момент вызова (Ignore: стал недействующим в этом кадре — не
            // реагирует, О-109 H2); опросы недействующих не отсекаются — их длительности идут
            if (kind == CallKind.Update && !instance.IsActive)
                return;
            if (kind == CallKind.BattleEnter && IsIndication(def))
            {
                ctx.Call(CallKind.Apply, in self, carrier, Array.Empty<object>());
                instance = Find(carrier, id);
                if (instance == null)
                    return;
            }

            CapsuleMechanism.Run<BuffLogicState, BuffSlotSource>(in call, in self, new BuffSlotSource(def, instance));
            AfterCall(def, ctx, call.Source, carrier, id);
        }

        /// <summary>
        /// Применение на новом экземпляре: заявка из носителя входа; по каждой цели — стэкинг (потеря баффа — факт,
        /// новый не ложится), снятие вытесняемых правилами по снимку их id (факт замены или обновления после
        /// подтверждения), создание, «действует» группы, отметка носителя, факт наложения, логики применения (кроме
        /// индикации вне боя), шаги после вызова
        /// </summary>
        /// <remarks>
        /// Наложение того же пресета из логик снятия вытесняемого обрывает ядро до факта и до создания: вытеснение во
        /// вложенном наложении снимает экземпляр, чьё снятие уже исполняется на стеке, — исключение
        /// <see cref="CalculationRunController.Call"/> (О-99).
        /// </remarks>
        /// <exception cref="InvalidOperationException">Носитель входа — не заявка наложения; цель — не носитель
        /// баффов; исключения вложенных вызовов ядра (<see cref="CalculationRunController.Call"/>), в том числе
        /// повторное снятие во время снятия при наложении того же пресета из логик снятия вытесняемого (О-99)</exception>
        private static void ApplyNew(BuffDefinition def, in CapsuleCall call)
        {
            if (!(call.Bearer is BuffApplyRequest request))
                throw new InvalidOperationException(
                    $"Наложение баффа «{def.GuidPreset}» на новом экземпляре: носитель входа — не заявка наложения " +
                    "(экземпляр создаёт только ApplyBuff).");
            var ctx = call.Context;
            var built = def.Built;
            var presetId = def.GuidPreset;
            var behavior = def.StackBehavior;
            var deferApply = IsApplyDeferred(def, ctx);
            var targets = call.Targets;
            for (var t = 0; t < targets.Count; t++)
            {
                var carrier = RequireCarrier(targets[t]);
                var set = carrier.Buffs;
                if (!BuffStackingRules.Admits(set, presetId, behavior, request.Power, out var displaces))
                {
                    ctx.AddRulesFact(FactKind.BuffLost, call.Source, carrier, null, presetId);
                    continue;
                }

                if (displaces)
                    Displace(def, ctx, call.Source, carrier);

                var instance = BuffInstanceController.Create(built, presetId, request.Power, request.Innate);
                set.Add(instance);
                set.RefreshGroup(presetId, behavior);
                ctx.MarkRecalc(carrier);
                ctx.AddRulesFact(FactKind.BuffApplied, call.Source, carrier, instance.Id, presetId);
                if (!deferApply)
                    CapsuleMechanism.Run<BuffLogicState, BuffSlotSource>(in call,
                        new CapsuleRef(built.Capsule, carrier, instance.Id), new BuffSlotSource(def, instance));
                AfterCall(def, ctx, call.Source, carrier, instance.Id);
            }
        }

        /// <summary>
        /// Вытеснение прежних (Replace, Refresh): до первого снятия — снимок id вытесняемых (локальный список — редкий
        /// путь, буферы ядра баффам недоступны); затем по снимку — повторный поиск, снятие правилами, факт замены или
        /// обновления, если экземпляр убран
        /// </summary>
        /// <remarks>
        /// Наложение того же пресета из логик снятия вытесняемого обрывает ядро до факта: его собственное вытеснение
        /// снимает экземпляр, чьё снятие исполняется на стеке, — исключение (О-99).
        /// </remarks>
        /// <exception cref="InvalidOperationException">Повторное снятие во время снятия — исключение ядра при снятии
        /// правилами (<see cref="CalculationRunController.Call"/>, О-99)</exception>
        private static void Displace(BuffDefinition def, CalculationContext ctx, object source, IBuffCarrier carrier)
        {
            var set = carrier.Buffs;
            var presetId = def.GuidPreset;
            List<string> displaced = null;
            for (var i = 0; i < set.Count; i++)
            {
                var previous = set.Get(i);
                if (BuffStackingRules.IsDisplaceable(previous, presetId))
                    (displaced ??= new List<string>()).Add(previous.Id);
            }

            if (displaced == null)
                return;
            var fact = def.StackBehavior == StackBehavior.Refresh ? FactKind.BuffRefreshed : FactKind.BuffReplaced;
            for (var i = 0; i < displaced.Count; i++)
            {
                var id = displaced[i];
                if (Find(carrier, id) == null)
                    continue;
                RemoveByRules(ctx, new CapsuleRef(def.Built.Capsule, carrier, id));
                if (Find(carrier, id) == null)
                    ctx.AddRulesFact(fact, source, carrier, id, presetId);
            }
        }

        /// <summary>
        /// Снятие экземпляра: логики снятия (кроме отключённого и индицированного вне боя — у него не было эффектов
        /// применения, О-93, О-97 В7) → повторный поиск → убрать из набора, «действует» группы, отметка носителя. Факта
        /// здесь нет — его пишет решающий шаг
        /// </summary>
        private static void Remove(BuffDefinition def, in CapsuleCall call, in CapsuleRef self, IBuffCarrier carrier,
            BuffInstance instance)
        {
            var ctx = call.Context;
            var skipLogics = instance.Disabled || IsApplyDeferred(def, ctx);
            if (!skipLogics)
                CapsuleMechanism.Run<BuffLogicState, BuffSlotSource>(in call, in self,
                    new BuffSlotSource(def, instance));
            var current = Find(carrier, self.CarrierId);
            if (current == null)
                return;
            var set = carrier.Buffs;
            set.Remove(current);
            set.RefreshGroup(def.GuidPreset, def.StackBehavior);
            ctx.MarkRecalc(carrier);
        }

        /// <summary>
        /// Шаги после вызова логик: повторный поиск (не найден — выход без факта); «действует» группы — изменилось →
        /// отметка носителя; клапан открыт → снятие правилами от имени автора клапана (ТЗ 2.5, О-109), после
        /// подтверждения — факт истечения с автором клапана
        /// </summary>
        /// <remarks>
        /// Снятие по клапану идёт под записью капсулы с автором клапана
        /// (<see cref="CalculationRunController.CallOnBehalf"/>): проверка цепочки считает его автором на стеке, и
        /// логика снятия, накладывающая тот же пресет, не запускает заново логику применения, открывшую клапан (О-61) —
        /// цикл обрывается правилом, а не предохранителем глубины.
        /// Клапан, открытый правилами (сила 0, автор — «без автора»), снимается без автора.
        /// </remarks>
        private static void AfterCall(BuffDefinition def, CalculationContext ctx, object source, IBuffCarrier carrier,
            string id)
        {
            var instance = Find(carrier, id);
            if (instance == null)
                return;
            if (carrier.Buffs.RefreshGroup(def.GuidPreset, def.StackBehavior))
                ctx.MarkRecalc(carrier);
            var valve = instance.Valve;
            if (!valve.IsOpen)
                return;
            RemoveByRules(ctx, new CapsuleRef(def.Built.Capsule, carrier, id), valve.Author);
            if (Find(carrier, id) == null)
                ctx.AddRulesFact(FactKind.BuffExpired, valve.Author, source, carrier, id, def.GuidPreset);
        }

        /// <summary>
        /// Снятие правилами — вложенный вызов с видом снятия (на вершине — запись капсулы: ветка от правил, О-101);
        /// источник — носитель, целей нет (О-97 В3). Без автора (замена, выход из боя, клапан правил) — через
        /// диспетчер <see cref="CalculationRunController.Call"/>; с автором клапана — через
        /// <see cref="CalculationRunController.CallOnBehalf"/> (запись капсулы несёт автора, О-109)
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="self">Снимаемый экземпляр</param>
        /// <param name="onBehalf">Автор, от чьего имени снятие; <see cref="LogicAuthor.None"/> — без автора</param>
        private static void RemoveByRules(CalculationContext ctx, in CapsuleRef self, LogicAuthor onBehalf = default)
        {
            if (onBehalf.IsNone)
                ctx.Call(CallKind.Remove, in self, self.Bearer, Array.Empty<object>());
            else
                ctx.CallOnBehalf(CallKind.Remove, in self, self.Bearer, Array.Empty<object>(), onBehalf);
        }

        /// <summary>Экземпляр по id в наборе носителя; нет — null</summary>
        private static BuffInstance Find(IBuffCarrier carrier, string id)
        {
            var set = carrier.Buffs;
            var index = set.IndexOf(id);
            return index < 0 ? null : set.Get(index);
        }

        /// <summary>Индикация: поведение вне боя откладывает эффекты применения до входа в бой (О-62)</summary>
        private static bool IsIndication(BuffDefinition def) =>
            def.OutOfBattle != null && def.OutOfBattle.DefersApplyEffects;

        /// <summary>
        /// Применение индикации отложено: индицированный бафф вне боя по режиму действия
        /// (<see cref="CallModeRules.IsOutOfBattle"/>) — логики применения при наложении и логики снятия не вызываются
        /// (эффектов применения не было, О-62, О-97 В7) — одно место правила
        /// </summary>
        private static bool IsApplyDeferred(BuffDefinition def, CalculationContext ctx) =>
            IsIndication(def) && CallModeRules.IsOutOfBattle(ctx.Mode);

        /// <summary>Модель — носитель баффов; иначе исключение</summary>
        /// <exception cref="InvalidOperationException">Модель не носитель баффов</exception>
        private static IBuffCarrier RequireCarrier(object model) =>
            model as IBuffCarrier ?? throw new InvalidOperationException(
                $"Капсула баффа: модель «{model}» не носитель баффов.");
    }
}
