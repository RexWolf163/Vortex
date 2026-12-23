#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Редакторная часть вида цели: описание под слотом и самопроверка — форма класса, затем параметры наследника. Зоны и
    /// способ выбора проверяет владелец слота вместе с составом способности. Данные не меняет.
    /// </summary>
    public abstract partial class TargetKind : ISelfCheck
    {
        /// <summary>Заголовок раскладушки вида в инспекторе — имя его типа</summary>
        protected string KindTitle => GetType().Name;

        /// <summary>Описание вида над его параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>Самопроверка вида цели; владелец слота подключает её к своей</summary>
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
