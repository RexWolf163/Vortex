using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Кадр реакции — одна порция воздействия и её последствия: вид и автор открывшего вызова, капсула, слот,
    /// источник, цели, цепочка источников, кадр-причина; накопители затронутых полей, итоги по меткам, изменения полей,
    /// отложенные вызовы и дочерние кадры — в порядке поступления. Только состояние: листовые операции в кадре (вклад,
    /// коррекция, постановка отложенного) — итерация 5, правила цикла кадра — итерация 8. Не сохраняется.
    /// </summary>
    public sealed class ReactionFrame
    {
        /// <summary>
        /// Кадр реакции
        /// </summary>
        /// <param name="kind">Вид обращения открывшего вызова</param>
        /// <param name="author">Автор открывшего вызова; <see cref="LogicAuthor.None"/> — владелец расчёта</param>
        /// <param name="capsuleRef">Капсула открывшего вызова; <c>default</c> — у корневого кадра: открывший вызов —
        /// запись корневой операции ядра (вызов владельца)</param>
        /// <param name="slotId">Id слота отложенного срабатывания; иначе null</param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">
        /// Цели — собственный массив кадра (копия, не заимствованный буфер контекста: кадр живёт всё действие, буфер той
        /// же глубины переиспользуется следующим кадром); массив после передачи не изменять. Кадр отложенного вызова
        /// берёт готовую копию из <see cref="DeferredCall.Targets"/>
        /// </param>
        /// <param name="chain">Цепочка источников до этого кадра</param>
        /// <param name="cause">Кадр-причина; у корневого — null</param>
        internal ReactionFrame(CallKind kind, LogicAuthor author, CapsuleRef capsuleRef, string slotId, object source,
            object[] targets, SourceChain chain, ReactionFrame cause)
        {
            Kind = kind;
            Author = author;
            CapsuleRef = capsuleRef;
            SlotId = slotId;
            Source = source;
            Targets = targets;
            Chain = chain;
            Cause = cause;
        }

        /// <summary>Вид обращения открывшего вызова</summary>
        public CallKind Kind { get; }

        /// <summary>Автор открывшего вызова; <see cref="LogicAuthor.None"/> — владелец расчёта</summary>
        public LogicAuthor Author { get; }

        /// <summary>
        /// Капсула открывшего вызова; <c>default</c> — у корневого кадра: открывший вызов — запись корневой операции ядра
        /// (вызов владельца)
        /// </summary>
        public CapsuleRef CapsuleRef { get; }

        /// <summary>Id слота отложенного срабатывания; иначе null</summary>
        public string SlotId { get; }

        /// <summary>Источник воздействия</summary>
        public object Source { get; }

        /// <summary>Цели воздействия — собственная копия кадра, валидна всё действие</summary>
        public IReadOnlyList<object> Targets { get; }

        /// <summary>Цепочка источников до этого кадра</summary>
        public SourceChain Chain { get; }

        /// <summary>Кадр-причина; у корневого — null</summary>
        public ReactionFrame Cause { get; }

        /// <summary>Накопители затронутых полей в порядке появления</summary>
        internal List<FieldAccumulator> Accumulators { get; } = new();

        /// <summary>Итоги по цели, полю и метке в порядке сведения</summary>
        internal List<FrameOutcome> Outcomes { get; } = new();

        /// <summary>Изменения значений полей в порядке применения</summary>
        internal List<FieldChange> Changes { get; } = new();

        /// <summary>Отложенные вызовы в порядке постановки</summary>
        internal List<DeferredCall> Deferred { get; } = new();

        /// <summary>Дочерние кадры в порядке постановки</summary>
        internal List<ReactionFrame> Children { get; } = new();

        /// <summary>Число накопителей</summary>
        public int AccumulatorCount => Accumulators.Count;

        /// <summary>Накопитель по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public FieldAccumulator GetAccumulator(int index) => Accumulators[index];

        /// <summary>Число итогов по меткам</summary>
        public int OutcomeCount => Outcomes.Count;

        /// <summary>Итог по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public FrameOutcome GetOutcome(int index) => Outcomes[index];

        /// <summary>Число изменений полей</summary>
        public int ChangeCount => Changes.Count;

        /// <summary>Изменение поля по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public FieldChange GetChange(int index) => Changes[index];

        /// <summary>Число отложенных вызовов</summary>
        public int DeferredCount => Deferred.Count;

        /// <summary>Отложенный вызов по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public DeferredCall GetDeferred(int index) => Deferred[index];

        /// <summary>Число дочерних кадров</summary>
        public int ChildCount => Children.Count;

        /// <summary>Дочерний кадр по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public ReactionFrame GetChild(int index) => Children[index];
    }
}
