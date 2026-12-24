#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Object = UnityEngine.Object;

namespace Vortex.BattleSystem.Examples.Character
{
    /// <summary>
    /// Показ замечаний самопроверки в инспекторе ассетов пакета. Ничего не запоминает: собранные замечания хранит ассет.
    /// </summary>
    internal static class CharacterIssueBox
    {
        /// <summary>
        /// Собрать замечания для показа. Исключение самопроверки не обрывает рисование инспектора: оно уходит в консоль,
        /// а вместо замечаний — одно, с причиной
        /// </summary>
        /// <param name="owner">Проверяемый ассет: на него укажет запись в консоли</param>
        /// <param name="check">Самопроверка ассета</param>
        internal static IReadOnlyList<SelfCheckIssue> Collect(Object owner, Func<IReadOnlyList<SelfCheckIssue>> check)
        {
            try
            {
                return check();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, owner);
                return new[]
                {
                    new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                        $"Проверка прервана, остальные замечания не собраны. {exception.GetType().Name}: " +
                        $"{exception.Message}")
                };
            }
        }

        /// <summary>
        /// Нарисовать по плашке на замечание; замечаний нет — ничего. Вызывать из метода с <c>[OnInspectorGUI]</c>
        /// </summary>
        /// <param name="issues">Собранные замечания</param>
        internal static void Draw(IReadOnlyList<SelfCheckIssue> issues)
        {
            foreach (var issue in issues)
                EditorGUILayout.HelpBox(issue.Field.Length > 0 ? $"{issue.Field}: {issue.Message}" : issue.Message,
                    issue.Kind switch
                    {
                        SelfCheckIssueKind.Error => MessageType.Error,
                        SelfCheckIssueKind.Warning => MessageType.Warning,
                        _ => MessageType.Info
                    });
        }
    }
}
#endif
