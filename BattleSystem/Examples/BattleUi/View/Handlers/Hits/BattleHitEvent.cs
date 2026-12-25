using System;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using UnityEngine.Events;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits
{
    /// <summary>
    /// Мост «удар в бою → событие с уроном»: на показанные попадания (<see cref="BattleShowBus.OnHit"/>) поднимает
    /// <see cref="onHit"/> с величиной изменения здоровья. Попадания одного кадра — одно событие в его конце, с
    /// наибольшей величиной. Периодический урон баффов (<see cref="PawnHit.BuffId"/>) — не удар и не учитывается.
    /// Фильтры: сторона цели (<see cref="side"/>) и исходы (<see cref="outcomes"/>).
    /// В событие подключается что угодно с параметром <c>int</c> — например, <c>RectShakeHandler.ShakeByDamage</c>
    /// (тряска экрана от урона)
    /// </summary>
    public class BattleHitEvent : MonoBehaviour
    {
        /// <summary>
        /// Сторона цели удара
        /// </summary>
        public enum HitSide
        {
            /// <summary>Любая цель.</summary>
            Any,

            /// <summary>Цель на стороне игрока.</summary>
            Player,

            /// <summary>Цель на стороне противника.</summary>
            Enemy,
        }

        [SerializeField, Tooltip("Чьи удары учитываются: по любой цели, по бойцам игрока или по противникам.")]
        private HitSide side = HitSide.Any;

        [SerializeField, Tooltip("Исходы удара, которые учитываются. Пусто — никакие.")]
        private HitOutcome[] outcomes = { HitOutcome.Damage };

        [SerializeField, Tooltip("Удар нанесён: наибольшая величина среди ударов этого кадра.")]
        private UnityEvent<int> onHit = new();

        /// <summary>Наибольшая величина среди ударов текущего кадра; -1 — ударов не было.</summary>
        private int _max = -1;

        private void OnEnable() => BattleShowBus.OnHit += OnHit;

        private void OnDisable()
        {
            BattleShowBus.OnHit -= OnHit;
            TimeController.RemoveCall(this);
            _max = -1;
        }

        private void OnHit(ExamplePawn pawn, PawnHit hit)
        {
            if (hit.BuffId != null || Array.IndexOf(outcomes, hit.Outcome) < 0 || !SideMatches(pawn))
                return;

            _max = Mathf.Max(_max, hit.Value);
            // Тот же владелец — один вызов в конце кадра на все удары кадра
            TimeController.Call(Raise, this);
        }

        private void Raise()
        {
            var value = _max;
            _max = -1;
            if (value >= 0)
                onHit.Invoke(value);
        }

        private bool SideMatches(ExamplePawn pawn)
        {
            if (side == HitSide.Any)
                return true;
            var isPlayer = BattleBus.Data.Index.GetByPawn(pawn).Side == BattleSides.Player;
            return isPlayer == (side == HitSide.Player);
        }
    }
}
