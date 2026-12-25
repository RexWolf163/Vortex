using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Признак: пока бафф действует, носитель заблокирован, под щитом, босс или не восстанавливает ману за ход, либо сам
    /// бафф считается вредным. От силы баффа не зависит.
    /// </summary>
    /// <remarks>
    /// Признак есть, если на его ключ отдан хотя бы один модификатор с величиной не 0; сама величина смысла не несёт. Имя
    /// поля заморожено: на нём держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class MarkBuff : BuffModifierLogic, ITriggeredLogic
    {
        [SerializeField, Tooltip("Какой признак даёт бафф.")]
        private BuffMark mark;

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description => mark switch
        {
            BuffMark.ActionBlocked => "Признак: носитель заблокирован.",
            BuffMark.Debuff => "Признак: бафф вредный, его снимает снятие дебаффов.",
            BuffMark.Shield => "Признак: носитель под щитом.",
            BuffMark.Boss => "Признак: носитель — босс.",
            BuffMark.ManaRegenBlocked => "Признак: мана за ход носителю не восстанавливается.",
            _ => throw UnknownMark()
        };

        /// <summary>Блокировка — «пропуск хода»; остальные признаки в способности не показывают</summary>
        public override BuffEffect Effect =>
            mark == BuffMark.ActionBlocked ? BuffEffect.TurnBlock : BuffEffect.None;

        /// <summary>Нет: признак от силы не зависит</summary>
        public override bool HasValue => false;

        /// <summary>Срабатывание есть только у блокировки — каждый пропущенный ход</summary>
        bool ITriggeredLogic.HasTriggers => mark == BuffMark.ActionBlocked;

        private protected override string ModifierKey => mark switch
        {
            BuffMark.ActionBlocked => ExampleModifierKeys.ActionBlocked,
            BuffMark.Debuff => ExampleModifierKeys.Debuff,
            BuffMark.Shield => ExampleModifierKeys.Shield,
            BuffMark.Boss => ExampleModifierKeys.Boss,
            BuffMark.ManaRegenBlocked => ExampleModifierKeys.ManaRegenBlocked,
            _ => throw UnknownMark()
        };

        private protected override ModifierType ModifierType => ModifierType.Additive;

        private protected override long GetMagnitude(long strength) => FixedPoint.Scale;

        private ArgumentOutOfRangeException UnknownMark() => new(nameof(mark), mark, "Неизвестный признак баффа.");
    }
}
