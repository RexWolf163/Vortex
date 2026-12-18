using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Abstractions
{
    /// <summary>
    /// Что ядро расчёта требует от правил носителей логик (баффов, способностей): собрать по модели участника реакторов,
    /// опрашиваемых, поля и капсулы пересчёта. Реализацию передаёт владелец расчёта в контекст.
    /// </summary>
    /// <remarks>
    /// Каждый метод только добавляет в буфер; очищает буфер вызывающий. Порядок добавления детерминирован (О-34). Не входит: исполнение пересчёта (ядро).
    /// </remarks>
    public interface ICalculationParticipant
    {
        /// <summary>
        /// Добавить капсулы, реагирующие на кадр (<c>update</c>), носителей логик модели
        /// </summary>
        /// <param name="model">Модель участника</param>
        /// <param name="buffer">Буфер вызывающего; очищает вызывающий</param>
        void CollectReactors(object model, List<CapsuleRef> buffer);

        /// <summary>
        /// Добавить капсулы, опрашиваемые в моменты хода, круга, границы боя и такта Idle, носителей логик модели
        /// </summary>
        /// <param name="model">Модель участника</param>
        /// <param name="kind">Вид опроса: состав опрашиваемых может зависеть от вида (на выходе из боя баффы отдают и
        /// отключённые — правила снимают их без логик, О-93)</param>
        /// <param name="buffer">Буфер вызывающего; очищает вызывающий</param>
        void CollectPolled(object model, CallKind kind, List<CapsuleRef> buffer);

        /// <summary>
        /// Добавить поля модели, подлежащие пересчёту, и капсулы участвующих носителей логик
        /// </summary>
        /// <param name="model">Модель участника</param>
        /// <param name="fields">Буфер полей; очищает вызывающий</param>
        /// <param name="capsules">Буфер капсул; очищает вызывающий</param>
        /// <param name="outOfBattle">
        /// Пересчёт вне боя (Idle, выход из боя, загрузка): участвуют только носители с модификаторами вне боя. Режим
        /// контекста этого не выражает — на выходе из боя он ещё «Бой» (отклонение О-46)
        /// </param>
        void CollectRecalc(object model, List<ParameterField> fields, List<CapsuleRef> capsules, bool outOfBattle);
    }
}
