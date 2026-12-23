#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть наложения баффа: самопроверка видов, баффа, режима и шанса. Данные не меняет.</summary>
    public sealed partial class ApplyBuff
    {
        /// <summary>
        /// Виды обращения — по режиму, вид цели задан, бафф есть в Database, режим существует; шанс от 1 до 100, если он
        /// действует
        /// </summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckTargetKind(issues, nameof(targetKind), this);
            KindSelfCheck.CheckValues(issues, this);
        }
    }
}
#endif
