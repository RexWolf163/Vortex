using Vortex.Unity.Extensions.Abstractions;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.SettingsSystem.Presets
{
    public abstract class SettingsPreset : SoData
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка для Data Tests: ассет настроек в папках <c>Resources</c> должен быть один. Наследник со
        /// своими правилами дополняет результат базового вызова.
        /// </summary>
        public virtual IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif
    }
}