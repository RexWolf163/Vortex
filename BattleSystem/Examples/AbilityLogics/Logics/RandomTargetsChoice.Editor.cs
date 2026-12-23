#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Редакторная часть «выбора случайных целей»: самопроверка вида кадра и приоритета. Данные не меняет.
    /// </summary>
    public sealed partial class RandomTargetsChoice
    {
        /// <summary>Вид кадра — предрасчёт, приоритет — 200</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues) =>
            KindSelfCheck.CheckReaction(issues, this);
    }
}
#endif
