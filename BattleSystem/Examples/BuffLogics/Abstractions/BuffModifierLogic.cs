using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Logics;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    /// <summary>
    /// Основа логик баффа, которые отдают один модификатор по одному ключу, пока бафф не погашен (остаток больше 0).
    /// Ключ, способ сведения и величину по силе баффа называет наследник.
    /// </summary>
    /// <remarks>
    /// Работает только у черты с полями остатка и силы: врождённой черте без остатка не подходит. Силу логика читает, но
    /// не пишет. Изменяемых полей у наследника быть не должно: экземпляр общий для всех пешек с этим баффом. Наследники —
    /// только в этом пакете.
    /// </remarks>
    [Serializable]
    public abstract partial class BuffModifierLogic : TraitModifierLogic, IFieldKeyUser
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Remaining, BuffFieldKeys.Strength };

        private protected BuffModifierLogic()
        {
        }

        /// <summary>Любой источник: логика отвечает на сбор модификаторов, а не на кадр</summary>
        public sealed override Type SourceType => null;

        /// <summary>Любая цель: логика отвечает на сбор модификаторов, а не на кадр</summary>
        public sealed override Type TargetType => null;

        /// <summary>Поля остатка и силы — они есть у каждого баффа, даже если сила ему не нужна</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Ключ, по которому бафф отдаёт модификатор</summary>
        private protected abstract string ModifierKey { get; }

        /// <summary>Способ сведения: прибавка или процент</summary>
        private protected abstract ModifierType ModifierType { get; }

        /// <summary>Величина модификатора ×100 со знаком</summary>
        /// <param name="strength">Сила баффа ×100</param>
        private protected abstract long GetMagnitude(long strength);
    }
}
