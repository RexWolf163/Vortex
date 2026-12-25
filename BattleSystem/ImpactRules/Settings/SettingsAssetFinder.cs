using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Поиск ассета настроек по типу во всех папках <c>Resources</c>: подпапка и имя файла не важны. Найденный ассет
    /// запоминается, и до конца сессии поиск не повторяется.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ассет нужен ровно один. Нет ни одного или их несколько — ассета нет, причина — в ответе: какой из нескольких
    /// верный, поиск не решает.</item>
    /// <item>В лог не пишет и исключений не бросает: отказ решает вызывающий. Неудача не запоминается.</item>
    /// <item>Память сбрасывается на старте сессии, а в редакторе — и при изменении файлов проекта: ассет могли перенести
    /// или добавить второй.</item>
    /// </list>
    /// </remarks>
    public static class SettingsAssetFinder
    {
        private static readonly Dictionary<Type, ScriptableObject> Found = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => Found.Clear();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void ResetOnProjectChange() => UnityEditor.EditorApplication.projectChanged += Found.Clear;
#endif

        /// <summary>Найти ассет настроек</summary>
        /// <typeparam name="T">Тип ассета</typeparam>
        /// <param name="problem">Почему ассета нет — готовая фраза; ассет найден — <c>null</c></param>
        /// <returns>Ассет; <c>null</c> — его нет или их несколько</returns>
        public static T Find<T>(out string problem) where T : ScriptableObject
        {
            problem = null;
            if (Found.TryGetValue(typeof(T), out var known) && known != null)
                return (T)known;

            var assets = Resources.LoadAll<T>(string.Empty);
            if (assets.Length == 1)
            {
                Found[typeof(T)] = assets[0];
                return assets[0];
            }

            problem = assets.Length == 0
                ? $"Ассет настроек {typeof(T).Name} не найден в папках Resources."
                : $"Ассетов настроек {typeof(T).Name} в папках Resources — {assets.Length}, а нужен один: " +
                  $"{string.Join(", ", assets.Select(asset => asset.name))}.";
            return null;
        }
    }
}
