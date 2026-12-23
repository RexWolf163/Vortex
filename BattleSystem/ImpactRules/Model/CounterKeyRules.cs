using System;
using System.Collections.Generic;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Правила ключей индивидуальных счётчиков пешки — один источник для создания пешки и для самопроверки пресета:
    /// ключи непусты и уникальны (порядково) и не совпадают с ключами обязательных счётчиков основы
    /// (<see cref="BaseCounterKeys.All"/>).
    /// </summary>
    public static partial class CounterKeyRules
    {
        /// <summary>Нарушения списка ключей: путь строки (или пусто — список целиком) и сообщение</summary>
        /// <param name="keys">Ключи индивидуальных счётчиков пешки</param>
        public static IEnumerable<(string Path, string Message)> Violations(IReadOnlyList<string> keys)
        {
            if (keys == null)
            {
                yield return (string.Empty, "Список ключей счётчиков не задан.");
                yield break;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var path = $"[{i}]";
                if (string.IsNullOrEmpty(key))
                    yield return (path, "Ключ счётчика не задан.");
                else if (!seen.Add(key))
                    yield return (path, $"Ключ счётчика «{key}» повторяется.");
                else if (IsBaseKey(key))
                    yield return (path, $"Ключ счётчика «{key}» совпадает с ключом счётчика основы.");
            }
        }

        private static bool IsBaseKey(string key)
        {
            foreach (var baseKey in BaseCounterKeys.All)
                if (string.Equals(baseKey, key, StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
