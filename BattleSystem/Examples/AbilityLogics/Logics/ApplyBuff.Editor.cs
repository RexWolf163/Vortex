#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Редакторная часть наложения баффа: самопроверка видов, баффа и режима, подпись для условия выше. Данные не меняет.
    /// </summary>
    public sealed partial class ApplyBuff
    {
        /// <summary>Как логику называет условие над ней: с именем баффа; бафф не выбран — без него</summary>
        internal string ConditionTitle => FindBuff(buffId) is { } buff
            ? $"{nameof(ApplyBuff)} «{buff.Name}»"
            : nameof(ApplyBuff);

        /// <summary>
        /// Виды обращения — по режиму, вид цели задан, бафф есть в Database, режим существует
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
