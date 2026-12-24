#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть реакции срока: самопроверка вида кадра. Данные не меняет.</summary>
    public sealed partial class BuffDurationReaction
    {
        /// <summary>Выбран ровно один вид кадра: удар или конец хода. С единицей срока вид здесь не сверяется</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues) =>
            BuffKindSelfCheck.Check(issues, FrameKindsField, FrameKinds,
                FrameKinds.Contains(ExampleCallKinds.Hit) ? ExampleCallKinds.Hit : ExampleCallKinds.TurnEnd);
    }
}
#endif
