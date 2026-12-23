#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть «перезарядки»: самопроверка вида кадра и приоритета. Данные не меняет.</summary>
    public sealed partial class ChargeRecovery
    {
        /// <summary>Вид кадра — начало хода, приоритет — «эффекты»</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues) =>
            KindSelfCheck.CheckReaction(issues, this);
    }
}
#endif
