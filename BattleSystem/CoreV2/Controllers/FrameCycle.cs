using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Цикл одного кадра реакции (ТЗ 1.1 «Кадр реакции»; И-Р2, И-Р4, И-Р7; отклонения О-35, О-92): открыть кадр →
    /// открывающий вызов капсулы → реакции update (участник-источник, затем цели) → закрытие (сведение накопителей,
    /// отметка участников с изменённой базой производного, пересчёт отмеченных) → последствия (отложенные вызовы по
    /// порядку, каждый — дочерний кадр, разрешается целиком; цепочка дочернего кадра — цепочка причины + автор
    /// постановки, он же вызванный слот, О-99) → закрыть кадр.
    /// </summary>
    /// <remarks>
    /// Ворот корневых операций и режима, выбора логик, правил носителей и арифметики сведения здесь нет: сведение —
    /// <see cref="SettlementRules"/>, пересчёт — <see cref="RecalcPass"/>, вызов капсулы — <see cref="CapsuleInvocation"/>,
    /// открытие и закрытие кадра — <see cref="CalculationContextController.EnterFrame"/> и
    /// <see cref="CalculationContextController.LeaveFrame"/>. Фактов закрытия в перечне фактов нет — шаг «факты» И-Р7 пуст.
    /// Буферы — по уровню «стек + глубина кадров» (О-92). Отката через <c>try/finally</c> нет: исключение оставляет
    /// глубину, стек и накопители — контекст испорчен (О-35). Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class FrameCycle
    {
        /// <summary>
        /// Провести кадр целиком: открыть, вызвать капсулу открывающего вызова, реакции, закрытие, последствия, закрыть
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид открывающего вызова</param>
        /// <param name="capsule">Капсула открывающего вызова; в кадре корневого вызова записывается <c>default</c>
        /// (открывший вызов — запись владельца)</param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">Собственный массив целей кадра (копия или общий пустой массив); после передачи не
        /// изменяется</param>
        /// <param name="chain">Цепочка источников кадра</param>
        /// <param name="cause">Кадр-причина; у корневого — null</param>
        /// <param name="author">Автор открывшего вызова; у корневого — <see cref="LogicAuthor.None"/></param>
        /// <param name="slotId">Id слота отложенного срабатывания; иначе null</param>
        /// <param name="idleElapsed">Прошедшее время такта Idle ×100 секунд; иначе 0</param>
        /// <remarks>
        /// Зовут корневые операции ядра (под записью вызова владельца на стеке) и последствия кадра (рекурсия по
        /// глубине кадров). Из логики и тела капсулы недостижим.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Предел глубины вызовов достигнут; кадр-причина отложенного вызова
        /// не совпадает с закрываемым кадром; исключения капсул, сведения и пересчёта</exception>
        /// <exception cref="OverflowException">Переполнение при сведении или пересчёте</exception>
        internal static void RunFrame(CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            object[] targets, SourceChain chain, ReactionFrame cause, LogicAuthor author, string slotId,
            int idleElapsed)
        {
            var frame = new ReactionFrame(kind, author, cause == null ? default : capsule, slotId, source, targets,
                chain, cause);
            ctx.EnterFrame(frame);
            CapsuleInvocation.Invoke(ctx, kind, capsule, source, targets, slotId, idleElapsed);
            Reactions(ctx, frame);
            Close(ctx, frame);
            Consequences(ctx, frame);
            ctx.LeaveFrame(frame);
        }

        /// <summary>
        /// Реакции update: реакторы участника-источника, затем каждой цели; модель, уже пройденная раньше (источник
        /// среди целей, повтор цели), пропускается — реакторы модели вызываются один раз за кадр (сравнение по ссылке)
        /// </summary>
        private static void Reactions(CalculationContext ctx, ReactionFrame frame)
        {
            var reactors = ctx.Buffers.RentCapsules(ctx.BufferLevel());
            var targets = frame.Targets;
            var source = frame.Source;
            React(ctx, frame, source, reactors);
            for (var i = 0; i < targets.Count; i++)
            {
                var model = targets[i];
                if (IsPassed(source, targets, i, model))
                    continue;
                React(ctx, frame, model, reactors);
            }
        }

        /// <summary>Реакторы одной модели по порядку — вызов update с источником и целями кадра</summary>
        private static void React(CalculationContext ctx, ReactionFrame frame, object model, List<CapsuleRef> reactors)
        {
            reactors.Clear();
            ctx.Participant.CollectReactors(model, reactors);
            for (var i = 0; i < reactors.Count; i++)
                CapsuleInvocation.Invoke(ctx, CallKind.Update, reactors[i], frame.Source, frame.Targets, null, 0);
        }

        /// <summary>Модель уже пройдена в префиксе «источник, цели 0…index−1» (линейно, по ссылке)</summary>
        private static bool IsPassed(object source, IReadOnlyList<object> targets, int index, object model)
        {
            if (ReferenceEquals(source, model))
                return true;
            for (var j = 0; j < index; j++)
                if (ReferenceEquals(targets[j], model))
                    return true;
            return false;
        }

        /// <summary>
        /// Закрытие кадра: по каждому накопителю — итоги меток, запечатывание, приращение первичного, изменение поля,
        /// отвязка; производное с изменённой базой отмечает свою цель (ТЗ 2.7, В11); затем пересчёт отмеченных
        /// участников с изменениями в кадр и сброс отметок
        /// </summary>
        /// <remarks>
        /// «Вне боя» пересчёта — по режиму действия контекста (<see cref="CallModeRules.IsOutOfBattle"/>): изменения
        /// кадров опроса выхода из боя считаются по правилам боя, на момент кадра; итоговый пересчёт «вне боя» выхода
        /// (<see cref="BattleBoundaryController.ExitBattle"/>) кадров не пишет — владелец читает текущие значения
        /// модели.
        /// </remarks>
        private static void Close(CalculationContext ctx, ReactionFrame frame)
        {
            var multipliers = ctx.Buffers.RentMultipliers(ctx.BufferLevel());
            var accumulators = frame.Accumulators;
            for (var i = 0; i < accumulators.Count; i++)
            {
                var acc = accumulators[i];
                var field = acc.Field;
                long exactSum = 0;
                for (var start = SettlementRules.NextTagStart(acc, 0);
                     start >= 0;
                     start = SettlementRules.NextTagStart(acc, start + 1))
                {
                    var tag = acc.GetContribution(start).Tag;
                    SettlementRules.SettleTag(acc, tag, ctx.Order, multipliers, out var raw, out var exact,
                        out var cancelled);
                    frame.Outcomes.Add(new FrameOutcome(acc.Target, field, tag, raw,
                        SettlementRules.ToShownResult(exact), cancelled));
                    exactSum = checked(exactSum + exact);
                }

                acc.SealAccumulator();
                var delta = SettlementRules.ToDelta(exactSum, field.Config.WholeUnits);
                field.AddToPrimary(delta, out var before, out var after);
                if (before != after)
                    frame.Changes.Add(new FieldChange(acc.Target, field, before, after, false));
                field.DetachAccumulator();
                if (before != after && field.Config.Kind == ParameterKind.Derived)
                    ctx.MarkRecalc(acc.Target);
            }

            var outOfBattle = CallModeRules.IsOutOfBattle(ctx.Mode);
            var dirty = ctx.DirtyParticipants;
            for (var i = 0; i < dirty.Count; i++)
                RecalcPass.Run(ctx, dirty[i], outOfBattle, frame);
            ctx.ClearMarks();
        }

        /// <summary>
        /// Последствия: отложенные вызовы кадра по порядку, каждый — дочерний кадр вида trigger с цепочкой
        /// <see cref="TriggerChain"/>, разрешается целиком до следующего (И-Р2)
        /// </summary>
        /// <exception cref="InvalidOperationException">Кадр-причина отложенного вызова — не этот кадр</exception>
        private static void Consequences(CalculationContext ctx, ReactionFrame frame)
        {
            var deferred = frame.Deferred;
            for (var i = 0; i < deferred.Count; i++)
            {
                var d = deferred[i];
                if (!ReferenceEquals(d.Cause, frame))
                    throw new InvalidOperationException(
                        $"Отложенный вызов автора «{d.Author}»: кадр-причина не совпадает с закрываемым кадром.");
                RunFrame(ctx, CallKind.Trigger, d.Capsule, d.Source, d.TargetsArray, TriggerChain(frame, in d),
                    d.Cause, d.Author, d.SlotId, 0);
            }
        }

        /// <summary>
        /// Цепочка дочернего кадра срабатывания (ТЗ 1.1 «Цепочка источников»; уточнение О-97 В2; О-99): цепочка
        /// кадра-причины + автор постановки. Автор постановки — он же вызванный слот: отложенный вызов ставит только
        /// собственный слот логики (<see cref="FrameController.QueueTrigger"/>), поэтому вызванный слот уже на пути
        /// своего кадра — его реакции update в этом кадре и повторное срабатывание в дочернем кадре блокируются (И-Р3);
        /// само срабатывание сверяется с цепочкой кадра-причины (<see cref="ChainRules"/>). Если постановка чужого слота
        /// появится в контракте, вызванный слот добавляется в цепочку отдельным узлом. Новый узел — одно выделение
        /// </summary>
        private static SourceChain TriggerChain(ReactionFrame cause, in DeferredCall d) => cause.Chain.With(d.Author);
    }
}
