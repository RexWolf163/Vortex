using System;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Постановка дочернего кадра баффа на его же носителя. Какой кадр ставить и когда, решает реакция.
    /// </summary>
    internal static class BuffFrameController
    {
        /// <summary>Поставить дочерний кадр: исполнитель — бафф, цель — его носитель</summary>
        /// <param name="context">Вход реакции, которая ставит кадр</param>
        /// <param name="buff">Бафф — хозяин реакции</param>
        /// <param name="callKind">Вид обращения кадра</param>
        /// <param name="data">Данные кадра; null — без данных</param>
        /// <exception cref="InvalidOperationException">Основа отклонила кадр</exception>
        internal static void Place(in ReactionContext context, TraitInstance buff, string callKind, object data)
        {
            if (!ChildFrameController.RequestChildFrame(in context, buff, callKind, new[] { buff.Owner }, data))
                throw new InvalidOperationException($"{buff}: основа отклонила дочерний кадр «{callKind}».");
        }
    }
}
