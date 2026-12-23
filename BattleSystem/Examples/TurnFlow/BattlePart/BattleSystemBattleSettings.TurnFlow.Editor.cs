#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Редакторная часть настроек боя от очереди ходов: самопроверка слота формулы — задана, затем замечания самой
    /// формулы. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemBattleSettings
    {
        partial void SelfCheckParts(List<SelfCheckIssue> issues)
        {
            if (!HasCountdownFormula)
            {
                issues.Add(Error(nameof(countdownFormula),
                    "Формула отсчёта хода не задана или её тип не найден (класс перенесён без [MovedFrom] или " +
                    "выключена сборка) — бой откажет в старте."));
                return;
            }

            issues.AddNested(nameof(countdownFormula), countdownFormula);
        }
    }
}
#endif
