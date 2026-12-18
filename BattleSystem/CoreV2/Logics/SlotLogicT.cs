using System;
using Vortex.BattleSystem.CoreV2.Abstractions;

namespace Vortex.BattleSystem.CoreV2.Logics
{
    /// <summary>
    /// Шаг поведения, исполняемый механизмом капсулы с состоянием <typeparamref name="TState"/> (доступ логики к своему
    /// носителю, например к экземпляру баффа). Механизма выбора и порядка вызова здесь нет — он в ядре.
    /// </summary>
    /// <typeparam name="TState">Состояние доступа логики к носителю; передаётся по <c>in</c>, не хранится</typeparam>
    [Serializable]
    public abstract class SlotLogic<TState> : SlotLogic
    {
        /// <summary>
        /// Исполнить шаг поведения на одно обращение. Наследник в другой сборке пишет <c>protected override</c>.
        /// </summary>
        /// <param name="call">Вход обращения</param>
        /// <param name="state">Состояние доступа к носителю на время вызова</param>
        protected internal abstract void Invoke(in CapsuleCall call, in TState state);
    }
}
