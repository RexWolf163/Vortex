#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Abstractions
{
    /// <summary>
    /// Редакторная часть ИИ: заголовок, описание над полями и самопроверка — форма класса, затем поля наследника. Данные
    /// не меняет.
    /// </summary>
    public abstract partial class PawnAi : ISelfCheck
    {
        /// <summary>Заголовок в инспекторе — имя типа</summary>
        protected string AiTitle => GetType().Name;

        /// <summary>Описание над полями</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>Замечания ИИ</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            AiTypeForm.Check(issues, GetType());
            SelfCheckParameters(issues);
            return issues;
        }

        /// <summary>Самопроверка полей наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
