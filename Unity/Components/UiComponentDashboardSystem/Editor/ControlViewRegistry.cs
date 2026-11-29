#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Соответствие «тип управляющего скрипта → вид его органов управления» по всем видам сборки, собранное один раз
    /// за домен, и выдача вида по типу или признака «вида нет». Тип подбирается точным совпадением: наследник скрипта
    /// без собственного вида получает «вида нет».
    /// </summary>
    internal static class ControlViewRegistry
    {
        private static Dictionary<Type, ControlView> _views;

        /// <summary>Вид органов управления для типа скрипта <paramref name="controlType"/>.</summary>
        /// <param name="controlType">Тип управляющего скрипта.</param>
        /// <param name="view">Вид для типа; <c>null</c>, если вида нет.</param>
        /// <returns><c>true</c> — вид есть; <c>false</c> — вида нет.</returns>
        public static bool TryGet(Type controlType, out ControlView view) =>
            (_views ??= Build()).TryGetValue(controlType, out view);

        [DidReloadScripts]
        private static void ResetCache() => _views = null;

        /// <summary>Собрать виды сборки; два вида на один тип скрипта — ошибка конфигурации (fast-fail).</summary>
        private static Dictionary<Type, ControlView> Build()
        {
            var views = new Dictionary<Type, ControlView>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<ControlView>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters)
                    continue;

                var view = (ControlView)Activator.CreateInstance(type);
                if (views.TryAdd(view.ControlType, view))
                    continue;

                var message =
                    $"[{nameof(ControlViewRegistry)}] Дубликат вида для {view.ControlType.Name}: {views[view.ControlType].GetType().Name} и {type.Name}.";
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }

            return views;
        }
    }
}
#endif
