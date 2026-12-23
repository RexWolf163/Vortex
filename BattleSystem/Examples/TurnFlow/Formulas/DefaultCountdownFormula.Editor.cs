#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.TurnFlow.Formulas
{
    /// <summary>Редакторная часть формулы по умолчанию: самопроверка «Базы». Данные не меняет.</summary>
    public sealed partial class DefaultCountdownFormula
    {
        /// <summary>«База» больше нуля — то же правило, что у расчёта</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (!IsValidBase(countdownBase))
                issues.Add(new SelfCheckIssue(nameof(countdownBase), SelfCheckIssueKind.Error,
                    $"«База» {countdownBase} должна быть больше 0 — расчёт откажет, бой уйдёт в «Отказ» на первой " +
                    "расстановке отсчётов."));
        }
    }
}
#endif
