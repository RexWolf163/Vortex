using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Правила карты параметров наследника — один источник для создания пешки и для самопроверки пресета: ключи непусты
    /// и уникальны (порядково); вид входит в перечисление; у ресурса есть ограничитель вида «ограничитель». Счётчиков в
    /// карте нет — их ключи проверяет <see cref="CounterKeyRules"/>.
    /// </summary>
    public static partial class ParameterMapRules
    {
        /// <summary>Нарушения карты: путь строки (или пусто — карта целиком) и сообщение</summary>
        /// <param name="map">Карта параметров</param>
        public static IEnumerable<(string Path, string Message)> Violations(IReadOnlyList<ParameterDefinition> map)
        {
            if (map == null)
            {
                yield return (string.Empty, "Карта параметров не задана.");
                yield break;
            }

            var byKey = new Dictionary<string, ParameterDefinition>(StringComparer.Ordinal);
            for (var i = 0; i < map.Count; i++)
            {
                var definition = map[i];
                var path = $"[{i}]";
                if (string.IsNullOrEmpty(definition.Key))
                    yield return (path, "Ключ параметра не задан.");
                else if (!byKey.TryAdd(definition.Key, definition))
                    yield return (path, $"Ключ параметра «{definition.Key}» повторяется.");
                if (!Enum.IsDefined(typeof(ParameterKind), definition.Kind))
                    yield return (path, $"Вид параметра {(int)definition.Kind} вне перечисления.");
            }

            for (var i = 0; i < map.Count; i++)
            {
                var definition = map[i];
                if (definition.Kind != ParameterKind.Resource)
                    continue;
                var limiterKey = definition.LimiterKey;
                if (string.IsNullOrEmpty(limiterKey) || !byKey.TryGetValue(limiterKey, out var limiter) ||
                    limiter.Kind != ParameterKind.Limiter)
                    yield return ($"[{i}]",
                        $"Ресурс «{definition.Key}»: ограничитель «{limiterKey}» не найден или не вида «ограничитель».");
            }
        }
    }
}
