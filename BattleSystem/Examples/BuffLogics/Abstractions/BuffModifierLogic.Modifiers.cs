using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    public abstract partial class BuffModifierLogic
    {
        /// <summary>
        /// Закрытый шаг: на свой ключ отдать один модификатор, пока бафф не погашен. На чужой ключ и у погашенного баффа —
        /// ничего
        /// </summary>
        /// <param name="parameterKey">Ключ запрошенного параметра</param>
        /// <param name="trait">Бафф; он же автор модификатора</param>
        /// <param name="buffer">Буфер вызывающего</param>
        /// <exception cref="KeyNotFoundException">Поле остатка или силы не объявлено в пресете</exception>
        protected sealed override void AddModifiers(string parameterKey, TraitInstance trait, List<Modifier> buffer)
        {
            if (!string.Equals(parameterKey, ModifierKey, StringComparison.Ordinal) ||
                BuffStateController.IsExtinguished(trait))
                return;
            buffer.Add(new Modifier(ModifierType, GetMagnitude(trait.GetValue(BuffFieldKeys.Strength)), parameterKey,
                trait));
        }

        /// <summary>Сила со знаком направления: «больше» — плюс, «меньше» — минус</summary>
        /// <param name="strength">Сила баффа ×100</param>
        /// <param name="direction">Направление</param>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестное направление</exception>
        private protected static long ApplyDirection(long strength, BuffDirection direction) => direction switch
        {
            BuffDirection.Increase => strength,
            BuffDirection.Decrease => -strength,
            _ => throw UnknownDirection(direction)
        };

        /// <summary>Направление словом — для описания логики</summary>
        /// <param name="direction">Направление</param>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестное направление</exception>
        private protected static string GetDirectionTitle(BuffDirection direction) => direction switch
        {
            BuffDirection.Increase => "больше",
            BuffDirection.Decrease => "меньше",
            _ => throw UnknownDirection(direction)
        };

        private static ArgumentOutOfRangeException UnknownDirection(BuffDirection direction) =>
            new(nameof(direction), direction, "Неизвестное направление баффа.");
    }
}
