#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>Показ замечаний самопроверки в инспекторе. Вызывать из метода с <c>[OnInspectorGUI]</c>.</summary>
    internal static class SelfCheckBox
    {
        /// <summary>По плашке на замечание; замечаний нет — ничего</summary>
        /// <param name="issues">Замечания самопроверки</param>
        internal static void Draw(IReadOnlyList<SelfCheckIssue> issues)
        {
            foreach (var issue in issues)
                EditorGUILayout.HelpBox($"{issue.Field}: {issue.Message}", issue.Kind switch
                {
                    SelfCheckIssueKind.Error => MessageType.Error,
                    SelfCheckIssueKind.Warning => MessageType.Warning,
                    _ => MessageType.Info
                });
        }
    }
}
#endif
