using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Свитчер по событиям боя (<see cref="ViewEventState"/>):
    /// <list type="bullet">
    /// <item><c>Default</c> — включение хэндлера, начало боя, <see cref="ResetToDefault"/>.</item>
    /// <item><c>PlayerTurnStart</c> / <c>AITurnStart</c> — ход дошёл до экрана (<see cref="BattleShowBus.OnTurnShown"/>),
    /// по стороне ходящего; пропуск хода — тоже ход.</item>
    /// <item><c>AIAttackStart</c> — атака противника началась на его пешке
    /// (<see cref="BattleShowBus.OnAttackStarted"/>).</item>
    /// <item><c>PlayerPawnsDamaged</c> / <c>AIPawnsDamaged</c> — показан удар с уроном
    /// (<see cref="BattleShowBus.OnTargetShown"/>, исход <see cref="HitOutcome.Damage"/>), по стороне цели.</item>
    /// </list>
    /// События одного кадра схлопываются: выставляется последнее (удар по нескольким целям — одно переключение). То же
    /// состояние подряд включается заново
    /// </summary>
    public class ViewEventSwitcher : MonoBehaviour
    {
        [SerializeField, StateSwitcher(typeof(ViewEventState))]
        private UIStateSwitcher switcher;

        /// <summary>
        /// Состояние, которое выставится в конце кадра
        /// </summary>
        private ViewEventState _next;

        private void OnEnable()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            BattleShowBus.OnTurnShown += OnTurnShown;
            BattleShowBus.OnAttackStarted += OnAttackStarted;
            BattleShowBus.OnTargetShown += OnTargetShown;
            ResetToDefault();
        }

        private void OnDisable()
        {
            BattleBus.OnStateChanged -= OnStateChanged;
            BattleShowBus.OnTurnShown -= OnTurnShown;
            BattleShowBus.OnAttackStarted -= OnAttackStarted;
            BattleShowBus.OnTargetShown -= OnTargetShown;
            TimeController.RemoveCall(this);
        }

        /// <summary>
        /// Вернуть свитчер в <c>Default</c> (в конце кадра, как и остальные события)
        /// </summary>
        public void ResetToDefault() => Show(ViewEventState.Default);

        private void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next == BattleState.Battle)
                ResetToDefault();
        }

        private void OnTurnShown(ExamplePawn pawn, TurnKind kind) =>
            Show(IsPlayer(pawn) ? ViewEventState.PlayerTurnStart : ViewEventState.AITurnStart);

        private void OnAttackStarted(AbilityShow show)
        {
            if (!IsPlayer(show.Caster))
                Show(ViewEventState.AIAttackStart);
        }

        private void OnTargetShown(AbilityShow show, AbilityShowTarget target)
        {
            if (target.Outcome == HitOutcome.Damage)
                Show(IsPlayer(target.Pawn) ? ViewEventState.PlayerPawnsDamaged : ViewEventState.AIPawnsDamaged);
        }

        /// <summary>
        /// Выставить состояние в конце кадра: события одного кадра схлопываются, выигрывает последнее
        /// </summary>
        private void Show(ViewEventState state)
        {
            _next = state;
            TimeController.Accumulate(Apply, this);
        }

        private void Apply()
        {
            // То же состояние подряд — слой включается заново
            if (switcher.State == (int)_next)
                switcher.Set(-1);
            switcher.Set(_next);
        }

        private static bool IsPlayer(ExamplePawn pawn) =>
            BattleBus.Data.Index.GetByPawn(pawn).Side == BattleSides.Player;
    }
}
