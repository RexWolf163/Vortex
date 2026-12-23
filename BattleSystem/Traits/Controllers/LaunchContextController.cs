using System;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Переходы контекста запуска — единственный писатель его изменяемых полей; вызывает только исполнитель.
    /// </summary>
    internal static class LaunchContextController
    {
        /// <summary>
        /// Шаг поставлен: на шаге 0 корень становится первым корнем запуска; корень становится корнем прошлого шага;
        /// номер шага растёт на 1
        /// </summary>
        /// <param name="context">Контекст запуска</param>
        /// <param name="root">Корень поставленного шага</param>
        /// <exception cref="ArgumentNullException">Нет корня</exception>
        internal static void StepPlaced(this LaunchContext context, RootView root)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));

            if (context.StepIndex == 0)
                context.FirstRoot = root;
            context.PreviousRoot = root;
            context.StepIndex++;
        }
    }
}
