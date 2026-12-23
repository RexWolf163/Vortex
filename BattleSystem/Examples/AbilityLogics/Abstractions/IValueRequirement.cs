using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика или вид цели, у которых годны не любые значения настройки. Негодные они называют сами, а спрашивает их
    /// <see cref="Controllers.LogicRequirementController"/>: способность с негодным значением не применяется — отказ до
    /// оплаты.
    /// </summary>
    internal interface IValueRequirement
    {
        /// <summary>Назвать негодные значения; годны все — ничего не дописать</summary>
        /// <param name="problems">Расхождения — дописывать в конец</param>
        void CheckValues(List<ValueProblem> problems);
    }
}
