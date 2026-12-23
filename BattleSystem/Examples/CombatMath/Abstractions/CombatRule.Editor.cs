#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Редакторная часть правила: описание под слотом и самопроверка — форма класса реализации, затем нарушения
    /// параметров. Данные не меняет.
    /// </summary>
    /// <remarks>
    /// Описание читается при каждой отрисовке инспектора: оно должно быть дешёвым и не бросать исключений.
    /// </remarks>
    public abstract partial class CombatRule : ISelfCheck
    {
        /// <summary>Заголовок раскладушки правила в инспекторе — имя его типа</summary>
        protected string RuleTitle => GetType().Name;

        /// <summary>Описание правила над его параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>
        /// Самопроверка правила: свой <c>[Serializable]</c> и конструктор без параметров, затем
        /// <see cref="Violations"/>
        /// </summary>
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
            foreach (var (field, message) in Violations())
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, message));
            return issues;
        }
    }
}
#endif
