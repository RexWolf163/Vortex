#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Squad.Abstractions
{
    /// <summary>
    /// Редакторная часть формулы опыта: описание в инспекторе и самопроверка параметров. Данные не меняет.
    /// </summary>
    [HideReferenceObjectPicker, ClassLabel("$FormulaTitle")]
    public abstract partial class ExperienceFormula : ISelfCheck
    {
        /// <summary>Заголовок раскладушки формулы в инспекторе — имя её типа</summary>
        protected string FormulaTitle => GetType().Name;

        /// <summary>Описание формулы над её параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>Самопроверка параметров формулы</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            SelfCheckParameters(issues);
            return issues;
        }

        /// <summary>Самопроверка параметров наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
