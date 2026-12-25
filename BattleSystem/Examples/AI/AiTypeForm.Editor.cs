#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI
{
    /// <summary>
    /// Общие проверки наследников, которых создаёт инспектор (ИИ и условия боя): форма класса и списки ключей.
    /// </summary>
    internal static class AiTypeForm
    {
        /// <summary>Свой <c>[Serializable]</c> и конструктор без параметров: без них данные не сохраняются</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="type">Точный тип элемента</param>
        internal static void Check(List<SelfCheckIssue> issues, Type type)
        {
            if (!type.IsDefined(typeof(SerializableAttribute), false))
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"Класс {type.Name} без собственного [Serializable]."));
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    Type.EmptyTypes, null) == null)
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"У класса {type.Name} нет конструктора без параметров."));
        }

        /// <summary>Пустые строки, повторы и ключи, которых нет среди известных</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Имя поля со списком</param>
        /// <param name="keys">Ключи</param>
        /// <param name="isKnown">Ключ известен</param>
        /// <param name="title">Чей это ключ — для сообщения: «Класс», «Бафф»</param>
        internal static void CheckKeys(List<SelfCheckIssue> issues, string field, IReadOnlyList<string> keys,
            Func<string, bool> isKnown, string title)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < keys.Count; i++)
            {
                string problem = null;
                if (string.IsNullOrEmpty(keys[i]))
                    problem = $"{title}: пустая строка.";
                else if (!seen.Add(keys[i]))
                    problem = $"{title} «{keys[i]}» повторяется.";
                else if (!isKnown(keys[i]))
                    problem = $"{title} «{keys[i]}» не найден.";
                if (problem != null)
                    issues.Add(new SelfCheckIssue($"{field}[{i}]", SelfCheckIssueKind.Error, problem));
            }
        }
    }
}
#endif
