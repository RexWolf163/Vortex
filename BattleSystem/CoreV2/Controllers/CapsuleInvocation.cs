using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Шаг «вызвать капсулу» (ТЗ 1.1 «Капсула»; отклонения О-35, О-86): запись капсулы (вид, ссылка, без логики) на
    /// стек → вход капсулы <see cref="CapsuleCall"/> → делегат капсулы → снятие записи с ожидаемым видом.
    /// </summary>
    /// <remarks>
    /// Одно из двух мест построения входа: вход капсулы — здесь (носитель и id — из ссылки на капсулу); вход логики с
    /// подстановкой носителя из <c>self</c> — <see cref="CapsuleMechanism.Run{TState,TSource}"/> (О-90). Ворот, режима,
    /// кадра и цепочки здесь нет — их проверяют вызывающие операции ядра. Отката через <c>try/finally</c> нет:
    /// исключение капсулы оставляет запись на стеке — контекст испорчен (О-35). Ядро однопоточно: операции не
    /// потокобезопасны.
    /// </remarks>
    internal static class CapsuleInvocation
    {
        /// <summary>
        /// Вызвать капсулу на одно обращение под записью капсулы на стеке вызовов
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид обращения</param>
        /// <param name="capsule">Капсула, привязанная к носителю; не <c>default</c></param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">Цели воздействия; живут только на время вызова</param>
        /// <param name="slotId">Id слота срабатывания; иначе null</param>
        /// <param name="idleElapsed">Прошедшее время такта Idle ×100 секунд; иначе 0</param>
        /// <param name="onBehalf">Автор «от имени» записи капсулы (вложенный вызов от правил — снятие по клапану,
        /// О-109); иначе <see cref="LogicAuthor.None"/></param>
        /// <remarks>
        /// Зовут цикл кадра (открывающий вызов, реакции), пересчёт (проходы) и вложенные вызовы. После возврата
        /// вершина стека — прежняя.
        /// </remarks>
        /// <exception cref="System.InvalidOperationException">Предел глубины вызовов достигнут (О-67); вершина стека
        /// после капсулы — не положенная запись; исключения капсулы</exception>
        internal static void Invoke(CalculationContext ctx, CallKind kind, in CapsuleRef capsule, object source,
            IReadOnlyList<object> targets, string slotId, int idleElapsed, LogicAuthor onBehalf = default)
        {
            var entry = new CallEntry(kind, capsule, null, onBehalf);
            ctx.PushCall(entry);
            var call = new CapsuleCall(kind, source, targets, ctx, capsule.Bearer, capsule.CarrierId, slotId,
                idleElapsed);
            capsule.Capsule(in call);
            ctx.PopCall(entry);
        }
    }
}
