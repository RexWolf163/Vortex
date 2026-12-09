using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.LocalizationSystem;

namespace Vortex.Unity.DataTestsSystem.Checks.Localization
{
    /// <summary>
    /// Где в сериализованных данных типа лежат ключи локализации: пути полей с <see cref="LocalizationKeyAttribute"/>
    /// относительно корня объекта (<c>key</c>, <c>groups[].keys[]</c>). Обход — как сериализует Unity: публичные
    /// и <c>[SerializeField]</c> поля, вложенные <c>[Serializable]</c>-классы и структуры, массивы и списки.
    /// Поля <c>[SerializeReference]</c> не обходятся: их объекты — отдельные корни (<c>references.RefIds</c>).
    /// </summary>
    internal sealed class LocalizationKeyFields
    {
        private const int MaxDepth = 8;

        private readonly Dictionary<Type, HashSet<string>> _paths = new();
        private readonly Dictionary<string, Type> _types = new(StringComparer.Ordinal);

        /// <summary>Имена всех полей с <see cref="LocalizationKeyAttribute"/> — фильтр значений при разборе.</summary>
        public HashSet<string> FieldNames { get; } = new(StringComparer.Ordinal);

        public LocalizationKeyFields()
        {
            foreach (var field in TypeCache.GetFieldsWithAttribute<LocalizationKeyAttribute>())
                FieldNames.Add(field.Name);
        }

        /// <summary>Пути ключей в объекте типа; пусто — ключей нет.</summary>
        public HashSet<string> PathsOf(Type type)
        {
            if (type == null)
                return EmptySet;
            if (_paths.TryGetValue(type, out var result))
                return result;

            result = new HashSet<string>(StringComparer.Ordinal);
            _paths[type] = result;
            Collect(type, string.Empty, result, 0, new HashSet<Type>());
            return result;
        }

        /// <summary>Тип по полному имени и имени сборки; null — не найден.</summary>
        public Type ResolveType(string assembly, string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return null;
            var key = $"{assembly}|{fullName}";
            if (_types.TryGetValue(key, out var type))
                return type;

            var clrName = fullName.Replace('/', '+');
            type = string.IsNullOrEmpty(assembly) ? null : Type.GetType($"{clrName}, {assembly}");
            if (type == null)
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    if ((type = asm.GetType(clrName)) != null)
                        break;
            _types[key] = type;
            return type;
        }

        private static readonly HashSet<string> EmptySet = new();

        private static void Collect(Type type, string prefix, HashSet<string> result, int depth, HashSet<Type> visiting)
        {
            if (depth > MaxDepth || !visiting.Add(type))
                return;

            for (var t = type; t != null && t != typeof(object) && t != typeof(MonoBehaviour) &&
                            t != typeof(ScriptableObject) && t != typeof(UnityEngine.Object); t = t.BaseType)
            {
                foreach (var field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                                  BindingFlags.DeclaredOnly))
                {
                    if (!IsSerialized(field))
                        continue;

                    var elementType = ElementType(field.FieldType, out var isCollection);
                    var path = prefix.Length == 0 ? field.Name : $"{prefix}.{field.Name}";
                    if (isCollection)
                        path += "[]";

                    if (field.IsDefined(typeof(LocalizationKeyAttribute), true))
                    {
                        if (elementType == typeof(string))
                            result.Add(path);
                        continue;
                    }

                    if (IsNestedSerializable(elementType))
                        Collect(elementType, path, result, depth + 1, visiting);
                }
            }

            visiting.Remove(type);
        }

        private static bool IsSerialized(FieldInfo field)
        {
            if (field.IsStatic || field.IsInitOnly || field.IsNotSerialized)
                return false;
            if (field.IsDefined(typeof(SerializeReference), true))
                return false;
            return field.IsPublic || field.IsDefined(typeof(SerializeField), true);
        }

        private static Type ElementType(Type type, out bool isCollection)
        {
            isCollection = false;
            if (type.IsArray)
            {
                isCollection = true;
                return type.GetElementType();
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                isCollection = true;
                return type.GetGenericArguments()[0];
            }

            return type;
        }

        private static bool IsNestedSerializable(Type type) =>
            type != null && !type.IsPrimitive && !type.IsEnum && type != typeof(string) &&
            !typeof(UnityEngine.Object).IsAssignableFrom(type) && !typeof(IEnumerable).IsAssignableFrom(type) &&
            type.IsDefined(typeof(SerializableAttribute), false) &&
            (type.Namespace == null || !type.Namespace.StartsWith("System", StringComparison.Ordinal));
    }
}
