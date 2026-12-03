#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using Vortex.SpineExtensions.Links.AnimationChains.Controllers;
using Vortex.SpineExtensions.Links.AnimationChains.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.SpineExtensions.Links.AnimationChains.Editor
{
    /// <summary>
    /// Инспектор <see cref="AnimationChain"/>: скелет и канал — штатной отрисовкой Odin (работают <c>ClassFilter</c> и
    /// <c>Min</c>), строка цели с признаком цикла, вход по умолчанию, штатный список пар, плашки замечаний самопроверки
    /// по видам и отладочные кнопки Play / PlayInstant (только при скелете Spine, активны в Play Mode).
    /// Имена выбираются из анимаций скелета; без скелета Spine — текстом
    /// </summary>
    public sealed class AnimationChainDrawer : OdinValueDrawer<AnimationChain>
    {
        /// <summary>Замечания самопроверки: считаются на Layout и держатся до следующего; null — ещё не считались</summary>
        private IReadOnlyList<SelfCheckIssue> _issues;

        protected override void DrawPropertyLayout(GUIContent label)
        {
            var chain = ValueEntry.SmartValue;
            if (Event.current.type == EventType.Layout)
                _issues = chain.SelfCheck();

            if (label != null)
            {
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                EditorGUI.indentLevel++;
            }

            Property.Children["skeleton"].Draw();
            Property.Children["channel"].Draw();

            var names = SpineAnimationPopup.TryGetAnimationNames(chain.Skeleton, out var found) ? found : null;
            DrawTarget(names);

            var defaultIncoming = Property.Children["defaultIncoming"];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(defaultIncoming.Label);
            SpineAnimationPopup.DrawLayout(defaultIncoming, names, SpineAnimationPopup.NonePlaceholder,
                GUILayout.MinWidth(80f));
            EditorGUILayout.EndHorizontal();

            Property.Children["entries"].Draw();

            DrawIssues();
            DrawDebugButtons(chain);

            if (label != null)
                EditorGUI.indentLevel--;
        }

        /// <summary>Строка цели: имя анимации | Loop</summary>
        private void DrawTarget(string[] names)
        {
            var target = Property.Children["target"];
            var loopProperty = Property.Children["loop"];

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(target.Label);
            SpineAnimationPopup.DrawLayout(target, names, null, GUILayout.MinWidth(80f));

            var loop = (bool)loopProperty.ValueEntry.WeakSmartValue;
            var newLoop = EditorGUILayout.ToggleLeft("Loop", loop, GUILayout.Width(48f));
            if (newLoop != loop)
                loopProperty.ValueEntry.WeakSmartValue = newLoop;
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>Плашки: ошибки одним блоком, предупреждения и «нет контекста» — другим</summary>
        private void DrawIssues()
        {
            if (_issues == null || _issues.Count == 0)
                return;

            var errors = Join(_issues.Where(issue => issue.Kind == SelfCheckIssueKind.Error));
            var warnings = Join(_issues.Where(issue => issue.Kind != SelfCheckIssueKind.Error));
            if (errors.Length > 0)
                EditorGUILayout.HelpBox(errors, MessageType.Error);
            if (warnings.Length > 0)
                EditorGUILayout.HelpBox(warnings, MessageType.Warning);
        }

        /// <summary>Отладочный запуск: только при скелете Spine; вне Play Mode кнопки неактивны</summary>
        private static void DrawDebugButtons(AnimationChain chain)
        {
            if (!SpineSkeletonLookup.IsSpineSkeleton(chain.Skeleton))
                return;

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Play"))
                    chain.Play();
                if (GUILayout.Button("PlayInstant"))
                    chain.PlayInstant();
                EditorGUILayout.EndHorizontal();
            }
        }

        private static string Join(IEnumerable<SelfCheckIssue> issues) =>
            string.Join("\n", issues.Select(issue => $"{issue.Field}: {issue.Message}"));
    }
}
#endif
