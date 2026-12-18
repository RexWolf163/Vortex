using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Abstractions
{
    /// <summary>
    /// Вход одного обращения к капсуле: вид, источник, цели, контекст, носитель (модель, на которой искать носителя
    /// логики), id носителя логики, id слота срабатывания и прошедшее время такта Idle. Передаётся по <c>in</c>, не
    /// хранится. Состояния носителя логики здесь нет. Не сохраняется.
    /// </summary>
    public readonly struct CapsuleCall
    {
        /// <summary>
        /// Вход обращения
        /// </summary>
        /// <param name="kind">Вид обращения</param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">Цели воздействия</param>
        /// <param name="context">Контекст расчёта действия</param>
        /// <param name="bearer">Носитель — модель, на которой искать носителя логики (экземпляр баффа, способность). При
        /// <see cref="CallKind.Apply"/> на новом экземпляре — непрозрачная заявка правил носителя (для баффа — сила и
        /// «врождённый», О-89): ядро её не толкует, логики её не видят (во вход логики механизм капсулы подставляет
        /// носителя из <c>self</c>, О-90)</param>
        /// <param name="carrierId">Id носителя логики; null — только при <see cref="CallKind.Apply"/> на новом экземпляре
        /// (экземпляра ещё нет — вход капсулы, ТЗ 1.1; id созданного экземпляра механизм капсулы получает параметром
        /// <c>self</c>). При Apply на существующем экземпляре (индикация на входе в бой) — id экземпляра; у капсул со
        /// слот-логиками (способность, владелец с логиками) — непустой во всех видах (автор логики требует непустой id,
        /// О-95)</param>
        /// <param name="slotId">Id слота для <see cref="CallKind.Trigger"/>; иначе null</param>
        /// <param name="idleElapsed">Прошедшее игровое время такта Idle ×100 секунд; иначе 0</param>
        /// <remarks>
        /// Вход строит только ядро (цикл кадра, операции ядра): так вид обращения, стек вызовов, режим и цепочка не
        /// обходятся. <c>default(CapsuleCall)</c> создать можно (ограничение структур) — вызов с ним падает на пустом
        /// контексте.
        /// </remarks>
        internal CapsuleCall(CallKind kind, object source, IReadOnlyList<object> targets, CalculationContext context,
            object bearer, string carrierId, string slotId, int idleElapsed)
        {
            Kind = kind;
            Source = source;
            Targets = targets;
            Context = context;
            Bearer = bearer;
            CarrierId = carrierId;
            SlotId = slotId;
            IdleElapsed = idleElapsed;
        }

        /// <summary>Вид обращения</summary>
        public CallKind Kind { get; }

        /// <summary>Источник воздействия</summary>
        public object Source { get; }

        /// <summary>Цели воздействия; обходить только <c>for</c></summary>
        public IReadOnlyList<object> Targets { get; }

        /// <summary>Контекст расчёта действия</summary>
        public CalculationContext Context { get; }

        /// <summary>
        /// Носитель — модель, на которой искать носителя логики; при <see cref="CallKind.Apply"/> на новом экземпляре —
        /// заявка правил носителя (во входе логики — носитель из <c>self</c>, О-89, О-90)
        /// </summary>
        public object Bearer { get; }

        /// <summary>
        /// Id носителя логики; null — только при <see cref="CallKind.Apply"/> на новом экземпляре; при Apply на
        /// существующем (индикация) — id экземпляра; у капсул со слот-логиками — непустой во всех видах (О-95)
        /// </summary>
        public string CarrierId { get; }

        /// <summary>Id слота для <see cref="CallKind.Trigger"/>; иначе null</summary>
        public string SlotId { get; }

        /// <summary>Прошедшее игровое время такта Idle ×100 секунд; иначе 0</summary>
        public int IdleElapsed { get; }
    }
}
