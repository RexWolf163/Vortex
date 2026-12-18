using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Шаг логики, отложенный в дочерний кадр: автор, капсула, слот, источник, цели и кадр-причина. Цепочки здесь
    /// нет — её строит кадр при исполнении. Не сохраняется.
    /// </summary>
    public readonly struct DeferredCall
    {
        /// <summary>
        /// Отложенный вызов
        /// </summary>
        /// <param name="author">Автор постановки</param>
        /// <param name="capsule">Капсула, привязанная к носителю</param>
        /// <param name="slotId">Id слота срабатывания</param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">Собственная копия целей — её делает правило постановки (известное выделение); массив
        /// после передачи не изменять</param>
        /// <param name="cause">Кадр-причина</param>
        internal DeferredCall(LogicAuthor author, CapsuleRef capsule, string slotId, object source,
            object[] targets, ReactionFrame cause)
        {
            Author = author;
            Capsule = capsule;
            SlotId = slotId;
            Source = source;
            TargetsArray = targets;
            Cause = cause;
        }

        /// <summary>Собственный массив целей — для кадра отложенного вызова без второй копии</summary>
        internal object[] TargetsArray { get; }

        /// <summary>Автор постановки</summary>
        public LogicAuthor Author { get; }

        /// <summary>Капсула, привязанная к носителю</summary>
        public CapsuleRef Capsule { get; }

        /// <summary>Id слота срабатывания</summary>
        public string SlotId { get; }

        /// <summary>Источник воздействия</summary>
        public object Source { get; }

        /// <summary>
        /// Цели — копия, сделанная правилом постановки: заимствованный список кадра к исполнению уже переиспользован.
        /// Копия — известное выделение памяти на отложенный вызов.
        /// </summary>
        public IReadOnlyList<object> Targets => TargetsArray;

        /// <summary>Кадр-причина</summary>
        public ReactionFrame Cause { get; }
    }
}
