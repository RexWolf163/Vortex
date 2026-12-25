#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть реакции на пропуск хода: самопроверка вида кадра. Данные не меняет.</summary>
    public sealed partial class SkippedTurnReaction
    {
        /// <summary>Выбран ровно один вид кадра — конец хода</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues) =>
            BuffKindSelfCheck.Check(issues, FrameKindsField, FrameKinds, ExampleCallKinds.TurnEnd);
    }
}
#endif
