#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using UnityEditor;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Inspector
{
    /// <summary>
    /// Меню выбора типа условия для кнопки «+» списка условий: дерево «родитель / тип», группы свёрнуты.
    /// Родитель — непосредственный базовый класс условия (например, <c>QuestConditionLogic/QuestCompleted</c>,
    /// <c>UnityConditionLogic/LogicGateCondition</c>). Подключается к спискам <see cref="ConditionListDropdownProcessor"/>.
    /// </summary>
    public static class ConditionTypeMenu
    {
        /// <summary>
        /// Пункты меню для списка условий <paramref name="property"/>: по экземпляру каждого создаваемого типа,
        /// совместимого с типом элемента списка. Экземпляры свежие на каждый вызов.
        /// </summary>
        public static IEnumerable<ValueDropdownItem> Items(InspectorProperty property)
        {
            var element = GetElementType(property.Info.TypeOfValue);
            if (element == null)
                return Enumerable.Empty<ValueDropdownItem>();

            return TypeCache.GetTypesDerivedFrom(element)
                .Append(element)
                .Where(IsCreatable)
                .Select(type => (type, path: $"{type.BaseType.GetNiceName()}/{type.GetNiceName()}"))
                .OrderBy(item => item.path, StringComparer.Ordinal)
                .Select(item => new ValueDropdownItem(item.path, Activator.CreateInstance(item.type)));
        }

        /// <summary>
        /// Тип элемента коллекции условий (массив или <see cref="IList{T}"/>); не коллекция условий — null.
        /// </summary>
        public static Type GetElementType(Type collection)
        {
            if (collection == null)
                return null;

            var element = collection.IsArray
                ? collection.GetElementType()
                : collection.IsGenericType && collection.GetGenericTypeDefinition() == typeof(List<>)
                    ? collection.GetGenericArguments()[0]
                    : null;

            return element != null && typeof(ConditionLogic).IsAssignableFrom(element) ? element : null;
        }

        /// <summary>Тип можно положить в список: конкретный, закрытый, с конструктором без параметров</summary>
        private static bool IsCreatable(Type type) =>
            !type.IsAbstract && !type.ContainsGenericParameters && type.GetConstructor(Type.EmptyTypes) != null;
    }
}
#endif
