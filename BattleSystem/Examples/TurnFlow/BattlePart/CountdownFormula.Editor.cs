#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Battle.Turns
{
    /// <summary>
    /// Редакторная часть формулы отсчёта: описание текущей формулы в инспекторе и самопроверка — свой
    /// <c>[Serializable]</c> и конструктор без параметров у класса реализации, затем параметры наследника. Данные не
    /// меняет.
    /// </summary>
    public abstract partial class CountdownFormula : ISelfCheck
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
            var type = GetType();
            if (!type.IsDefined(typeof(SerializableAttribute), false))
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"Класс {type.Name} без собственного [Serializable]."));
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    Type.EmptyTypes, null) == null)
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"У класса {type.Name} нет конструктора без параметров."));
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
