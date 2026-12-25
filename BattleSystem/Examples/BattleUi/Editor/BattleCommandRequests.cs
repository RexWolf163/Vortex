#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Vortex.BattleSystem.Examples.BattleUi.Editor
{
    /// <summary>
    /// Запросы боя из сценариев Naninovel: команды <c>@battle {пул} field:{поле}</c> во всех <c>.nani</c> проекта —
    /// какие пулы противников и поля боя они запускают. Сценарии читаются как текст: сборка боя не зависит от
    /// Naninovel, а команда <c>@battle</c> лежит в основной сборке проекта.
    /// </summary>
    /// <remarks>
    /// Разбираются только строки-команды (<c>@battle …</c> с любым отступом); комментарии (<c>;</c>) пропускаются,
    /// встроенные в реплику команды (<c>[battle …]</c>) не ищутся. Пул — безымянный параметр, первый после имени
    /// команды; поле — параметр <c>field</c>. Значение с выражением (<c>{…}</c>) статически не прочитать — оно
    /// попадает в <see cref="Requests.Dynamic"/>.
    /// </remarks>
    public static class BattleCommandRequests
    {
        private const string ScriptExtension = ".nani";

        private static readonly Regex BattleCommand =
            new(@"^\s*@battle(?<args>(?:\s.*)?)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex PoolParameter =
            new(@"^\s+(?:""(?<value>[^""]*)""|(?<value>[^\s:""]+))(?=\s|$)", RegexOptions.CultureInvariant);

        private static readonly Regex FieldParameter =
            new(@"(?:^|\s)field:(?:""(?<value>[^""]*)""|(?<value>\S*))",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Место команды в сценарии: путь ассета и номер строки (с 1).</summary>
        public readonly struct Spot
        {
            public Spot(string path, int line)
            {
                Path = path;
                Line = line;
            }

            public string Path { get; }
            public int Line { get; }

            public override string ToString() => $"{System.IO.Path.GetFileName(Path)}:{Line}";
        }

        /// <summary>Запросы одного параметра команды (пула или поля).</summary>
        public sealed class Requests
        {
            /// <summary>Id → места запросов. Сравнение id — с учётом регистра, как у поиска в бою.</summary>
            public Dictionary<string, List<Spot>> Ids { get; } = new(StringComparer.Ordinal);

            /// <summary>Команды, где параметр не задан или пуст.</summary>
            public List<Spot> Missing { get; } = new();

            /// <summary>Команды, где параметр задан выражением: статически не проверить.</summary>
            public List<Spot> Dynamic { get; } = new();

            internal void Add(string value, Spot spot)
            {
                if (value.Length == 0)
                    Missing.Add(spot);
                else if (value.Contains("{"))
                    Dynamic.Add(spot);
                else
                {
                    if (!Ids.TryGetValue(value, out var spots))
                        Ids[value] = spots = new List<Spot>();
                    spots.Add(spot);
                }
            }
        }

        /// <summary>Итог обхода сценариев.</summary>
        public sealed class Result
        {
            /// <summary>Сколько сценариев прочитано.</summary>
            public int Scripts { get; internal set; }

            /// <summary>Пулы противников (безымянный параметр).</summary>
            public Requests Pools { get; } = new();

            /// <summary>Поля боя (параметр <c>field</c>).</summary>
            public Requests Fields { get; } = new();
        }

        /// <summary>Прочитать все сценарии проекта и собрать запросы пулов и полей боя.</summary>
        public static Result Collect()
        {
            var result = new Result();
            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    !path.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase))
                    continue;

                result.Scripts++;
                var lines = File.ReadAllLines(path);
                for (var i = 0; i < lines.Length; i++)
                {
                    var command = BattleCommand.Match(lines[i]);
                    if (command.Success)
                        Read(command.Groups["args"].Value, new Spot(path, i + 1), result);
                }
            }

            return result;
        }

        private static void Read(string args, Spot spot, Result result)
        {
            var pool = PoolParameter.Match(args);
            result.Pools.Add(pool.Success ? pool.Groups["value"].Value.Trim() : string.Empty, spot);

            var field = FieldParameter.Match(args);
            result.Fields.Add(field.Success ? field.Groups["value"].Value.Trim() : string.Empty, spot);
        }
    }
}
#endif
