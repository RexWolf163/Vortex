using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.UI.Misc;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits
{
    /// <summary>
    /// Событие удара в шину показа боя (<see cref="BattleShowBus"/>) от пешки атакующего — пешки из хранилища. Вызов —
    /// <see cref="Fire"/> (например, из события хореографии удара) или
    /// включение объекта (<see cref="fireOnEnable"/>: слои свитчера, <c>EnableDelayForChild</c> для цепных ударов)
    /// </summary>
    public class BattleStrikeHandler : DataStorageView<PawnShowData>
    {
        public enum StrikeEvent
        {
            /// <summary>
            /// Удар нанесён — цели играют реакцию
            /// </summary>
            Hit,

            /// <summary>
            /// Удар окончен — показ применения закрывается, бой идёт дальше
            /// </summary>
            Finish,
        }

        [SerializeField] private StrikeEvent strikeEvent;

        /// <summary>
        /// Удар по всем целям сразу
        /// </summary>
        [SerializeField, ShowIf(nameof(IsHit))]
        private bool allTargets = true;

        /// <summary>
        /// Номер цели в списке целей, с 1 — для цепных ударов. Номер вне списка — ничего
        /// </summary>
        [SerializeField, Min(1), ShowIf(nameof(IsSingleTarget))]
        private int targetNumber = 1;

        /// <summary>
        /// Отправить событие при включении объекта
        /// </summary>
        [SerializeField] private bool fireOnEnable;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (fireOnEnable)
                Fire();
        }

        protected override void OnDataUpdated()
        {
        }

        private bool IsHit => strikeEvent == StrikeEvent.Hit;

        private bool IsSingleTarget => IsHit && !allTargets;

        /// <summary>
        /// Отправить событие в шину. Без бойца в хранилище — ничего
        /// </summary>
        [Button]
        public void Fire()
        {
            if (Data == null)
                return;
            if (strikeEvent == StrikeEvent.Hit)
            {
                BattleShowBus.Hit(Data.Pawn, allTargets ? 0 : targetNumber);
                return;
            }

            var show = BattleShowBus.GetShow(Data.Pawn);
            if (show is { IsStarted: true })
                BattleShowBus.Finish(show);
        }
    }
}
