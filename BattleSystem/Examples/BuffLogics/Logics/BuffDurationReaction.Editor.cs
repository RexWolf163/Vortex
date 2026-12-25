#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть реакции срока: самопроверка видов кадра. Данные не меняет.</summary>
    public sealed partial class BuffDurationReaction
    {
        /// <summary>
        /// Выбрано либо начало хода, либо конец хода, либо удар вместе с периодическим уроном. С единицей срока виды здесь
        /// не сверяются
        /// </summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues)
        {
            if (FrameKinds.Contains(ExampleCallKinds.Hit) || FrameKinds.Contains(ExampleCallKinds.PeriodicDamage))
                BuffKindSelfCheck.Check(issues, FrameKindsField, FrameKinds, ExampleCallKinds.Hit,
                    ExampleCallKinds.PeriodicDamage);
            else
                BuffKindSelfCheck.Check(issues, FrameKindsField, FrameKinds,
                    FrameKinds.Contains(ExampleCallKinds.TurnStart)
                        ? ExampleCallKinds.TurnStart
                        : ExampleCallKinds.TurnEnd);
        }
    }
}
#endif
