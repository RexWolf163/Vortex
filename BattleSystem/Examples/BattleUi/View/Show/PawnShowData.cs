using System;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Данные пешки на экране — их кладёт в хранилище префаба тот, кто ставит пешку. Связывает участника боя с
    /// компонентами префаба: сам участник — модель расчёта, компоненты её только читают
    /// </summary>
    public sealed class PawnShowData : IReactiveData
    {
        /// <summary>Участник боя</summary>
        public ExamplePawn Pawn { get; }

        /// <summary>
        /// Участник не меняется — событие не поднимается. Об изменениях того, что видно на экране, сообщает
        /// <see cref="BattleShowBus.OnShownChanged"/>
        /// </summary>
        public event Action OnUpdateData
        {
            add { }
            remove { }
        }

        /// <param name="pawn">Участник боя</param>
        /// <exception cref="ArgumentNullException">Участник не задан</exception>
        public PawnShowData(ExamplePawn pawn) => Pawn = pawn ?? throw new ArgumentNullException(nameof(pawn));
    }
}
