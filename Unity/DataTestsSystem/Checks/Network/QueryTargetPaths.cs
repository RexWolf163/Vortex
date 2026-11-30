using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Model;

namespace Vortex.Unity.DataTestsSystem.Checks.Network
{
    /// <summary>
    /// Пути полей <see cref="QueryTarget"/> внутри типа по правилам сериализации Unity: открытые поля и поля
    /// с <c>[SerializeField]</c>, кроме статических, readonly, <c>[NonSerialized]</c> и
    /// <c>[SerializeReference]</c> (объекты по ссылке разбираются по своему типу); вглубь —
    /// <c>[Serializable]</c>-классы и структуры, массивы и <c>List&lt;T&gt;</c>.
    /// </summary>
    /// <remarks>
    /// Путь нормализован: индекс элемента — <c>[]</c> (<c>targets[].banner</c>). Пустой путь — сам тип и есть
    /// <see cref="QueryTarget"/> (объект <c>[SerializeReference]</c>). Кэш — на прогон.
    /// </remarks>
    internal sealed class QueryTargetPaths
    {
        // Предел вложенности сериализации Unity
        private const int MaxDepth = 10;

        private static readonly Regex IndexRegex = new(@"\[\d+\]", RegexOptions.Compiled);

        private readonly Dictionary<Type, HashSet<string>> _cache = new();
        private HashSet<string> _allPaths;

        // Нормализованные пути полей QueryTarget в типе; пусто — полей нет
        private HashSet<string> Of(Type type)
        {
            if (_cache.TryGetValue(type, out var paths))
                return paths;

            paths = new HashSet<string>(StringComparer.Ordinal);
            if (type == typeof(QueryTarget))
                paths.Add(string.Empty);
            else
                Collect(type, string.Empty, paths, 0);
            _cache[type] = paths;
            return paths;
        }

        /// <summary>Путь — поле <see cref="QueryTarget"/> в типе.</summary>
        public bool Contains(Type type, string path) => type != null && Of(type).Contains(Normalize(path));

        /// <summary>
        /// Путь встречается как путь поля <see cref="QueryTarget"/> хоть в каком-то сериализуемом типе проекта.
        /// Для переопределений, тип цели которых не определился.
        /// </summary>
        public bool IsKnownPath(string path)
        {
            if (_allPaths == null)
            {
                _allPaths = new HashSet<string>(StringComparer.Ordinal);
                foreach (var type in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
                    _allPaths.UnionWith(Of(type));
                foreach (var type in TypeCache.GetTypesDerivedFrom<ScriptableObject>())
                    _allPaths.UnionWith(Of(type));
            }

            return _allPaths.Contains(Normalize(path));
        }

        /// <summary><c>list[3].field</c> → <c>list[].field</c>.</summary>
        public static string Normalize(string path) => IndexRegex.Replace(path, "[]");

        private static void Collect(Type type, string prefix, HashSet<string> result, int depth)
        {
            if (depth > MaxDepth || type.ContainsGenericParameters)
                return;

            for (var current = type; current != null && !IsSerializationRoot(current); current = current.BaseType)
                foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!IsSerialized(field))
                        continue;

                    var path = prefix.Length == 0 ? field.Name : $"{prefix}.{field.Name}";
                    var fieldType = field.FieldType;
                    if (TryGetElementType(fieldType, out var elementType))
                    {
                        fieldType = elementType;
                        path += "[]";
                    }

                    if (fieldType == typeof(QueryTarget))
                        result.Add(path);
                    else if (IsComposite(fieldType))
                        Collect(fieldType, path, result, depth + 1);
                }
        }

        private static bool IsSerializationRoot(Type type) =>
            type == typeof(object) || type == typeof(UnityEngine.Object) || type == typeof(ScriptableObject) ||
            type == typeof(MonoBehaviour) || type == typeof(Behaviour) || type == typeof(Component) ||
            type == typeof(ValueType);

        private static bool IsSerialized(FieldInfo field) =>
            !field.IsStatic && !field.IsInitOnly && !field.IsNotSerialized
            && (field.IsPublic || field.IsDefined(typeof(SerializeField), false))
            && !field.IsDefined(typeof(SerializeReference), false);

        private static bool TryGetElementType(Type type, out Type elementType)
        {
            if (type.IsArray && type.GetArrayRank() == 1)
            {
                elementType = type.GetElementType();
                return true;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                elementType = type.GetGenericArguments()[0];
                return true;
            }

            elementType = null;
            return false;
        }

        private static bool IsComposite(Type type) =>
            type.IsSerializable && !type.IsPrimitive && !type.IsEnum && type != typeof(string)
            && !type.IsAbstract && !type.IsInterface && !typeof(UnityEngine.Object).IsAssignableFrom(type);
    }
}
