#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Character.Abstractions
{
    /// <summary>
    /// Редакторная часть формулы роста: описание текущей формулы в инспекторе и самопроверка — форма класса реализации,
    /// затем параметры наследника. Данные не меняет.
    /// </summary>
    [HideReferenceObjectPicker, ClassLabel("$FormulaTitle")]
    public abstract partial class GrowthFormula : ISelfCheck
    {
        /// <summary>Заголовок раскладушки формулы в инспекторе — имя её типа</summary>
        protected string FormulaTitle => GetType().Name;

        /// <summary>Описание формулы над её параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>Самопроверка формулы: форма класса, затем параметры наследника</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            CharacterTypeForm.Check(issues, string.Empty, GetType());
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
