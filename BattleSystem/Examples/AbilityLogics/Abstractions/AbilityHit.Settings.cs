using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>Общая настройка удара: кого бьёт и можно ли от него увернуться.</summary>
    /// <remarks>Имена полей заморожены: на них держатся данные пресетов.</remarks>
    public abstract partial class AbilityHit : ITargetKindUser
    {
        [SerializeReference, InlineProperty, Tooltip("Кого бьёт эта логика.")]
        private TargetKind targetKind;

        [SerializeField, Tooltip("Цель может увернуться. Выключено — удар попадает всегда, поправка не действует.")]
        private bool canEvade = true;

        [SerializeField, Tooltip("Поправка к шансу уклонения цели, процентные пункты: минус — попасть легче.")]
        private int dodgeAdjustment;

        /// <summary>Вид цели удара</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Цель может увернуться</summary>
        public bool CanEvade => canEvade;

        /// <summary>Поправка к шансу уклонения цели, процентные пункты</summary>
        public int DodgeAdjustment => dodgeAdjustment;
    }
}
