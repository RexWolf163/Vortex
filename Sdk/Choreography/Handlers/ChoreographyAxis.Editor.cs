#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.Choreography.Items;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Choreography.TimeLinks;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Редакторная часть оси: тип связи со временем для настройки свитчера (несериализуемая выпадашка наследников;
    /// автозаполнение типом первой связи в состояниях свитчера, иначе красное <c>[Choose]</c>) и кнопка
    /// «Настроить свитчер».
    /// </summary>
    /// <remarks>
    /// «Настроить свитчер»: хореограф — в родителях; свитчер рядом (добавляется, если его нет); состояния
    /// приводятся к словарю точек по именам и порядку (недостающие — пустыми, лишние не удаляются — ошибка в лог);
    /// <c>[Default]</c> не дополняется; в остальные состояния, где их нет, — клапан и связь выбранного типа
    /// с хозяином-этой осью. Правка — через <see cref="SerializedObject"/> с записью в Undo; пакет свитчеров не меняется.
    /// </remarks>
    public partial class ChoreographyAxis
    {
        private const string ChooseLabel = "[Choose]";

        /// <summary>Тип связи для «Настроить свитчер»; не сериализуется.</summary>
        private Type _linkType;

        [ShowInInspector, ValueDropdown("GetLinkTypeItems"), GUIColor("GetLinkTypeColor"), LabelText("Связь со временем")]
        [PropertyOrder(10)]
        private Type LinkType
        {
            get => _linkType ??= FindUsedLinkType();
            set => _linkType = value;
        }

        /// <summary>Наследники связи, которые создаёт выпадашка элементов свитчера, и пункт «не выбрано».</summary>
        private ValueDropdownList<Type> GetLinkTypeItems()
        {
            var items = new ValueDropdownList<Type> { { ChooseLabel, null } };
            foreach (var type in UIStateSwitcher.StateData.GetDerivedTypes<ChoreographyTimeLink>())
                items.Add(type.Name, type);
            return items;
        }

        private Color GetLinkTypeColor() => LinkType == null ? Color.red : Color.white;

        /// <summary>Тип первой связи в состояниях свитчера; нет — <c>null</c>.</summary>
        private Type FindUsedLinkType()
        {
            if (switcher == null)
                return null;
            foreach (var state in switcher.States)
            foreach (var item in state.StateItems)
                if (item is ChoreographyTimeLink)
                    return item.GetType();
            return null;
        }

        [Button("Настроить свитчер"), PropertyOrder(11)]
        private void SetupSwitcher()
        {
            var choreographer = GetComponentInParent<Choreographer>(true);
            if (choreographer == null)
            {
                Debug.LogError($"[Choreography] ось «{name}»: хореограф в родителях не найден.", this);
                return;
            }

            if (LinkType == null)
            {
                Debug.LogError($"[Choreography] ось «{name}»: выберите тип связи со временем.", this);
                return;
            }

            if (switcher == null)
            {
                var neighbor = GetComponent<UIStateSwitcher>();
                if (neighbor == null)
                    neighbor = Undo.AddComponent<UIStateSwitcher>(gameObject);
                Undo.RecordObject(this, "Setup choreography switcher");
                switcher = neighbor;
                EditorUtility.SetDirty(this);
            }

            var points = choreographer.EditorScheme.Points;
            var serialized = new SerializedObject(switcher);
            var states = serialized.FindProperty("states");

            AlignStates(states, points);
            serialized.ApplyModifiedProperties();
            serialized.Update();

            for (var i = ChoreographyScheme.DefaultPointIndex + 1; i < points.Count; i++)
                FillState(states.GetArrayElementAtIndex(i).FindPropertyRelative("stateItems"));
            serialized.ApplyModifiedProperties();

            if (states.arraySize > points.Count)
                Debug.LogError($"[Choreography] ось «{name}»: лишние состояния ({states.arraySize} при " +
                               $"{points.Count} точках) — удалите вручную.", switcher);
        }

        /// <summary>
        /// Состояния по словарю: для точки i — состояние с тем же именем переносится на место i; нет такого —
        /// вставляется пустое с этим именем.
        /// </summary>
        private static void AlignStates(SerializedProperty states, IReadOnlyList<string> points)
        {
            for (var i = 0; i < points.Count; i++)
            {
                var found = -1;
                for (var j = i; j < states.arraySize; j++)
                    if (states.GetArrayElementAtIndex(j).FindPropertyRelative("name").stringValue == points[i])
                    {
                        found = j;
                        break;
                    }

                if (found >= 0)
                {
                    if (found != i)
                        states.MoveArrayElement(found, i);
                    continue;
                }

                states.InsertArrayElementAtIndex(i); // копия соседнего — элементы чистим
                var inserted = states.GetArrayElementAtIndex(i);
                inserted.FindPropertyRelative("stateItems").arraySize = 0;
                inserted.FindPropertyRelative("name").stringValue = points[i];
            }
        }

        /// <summary>Клапан и связь выбранного типа с хозяином-этой осью — если их в состоянии нет.</summary>
        private void FillState(SerializedProperty items)
        {
            var hasValve = false;
            var hasLink = false;
            for (var i = 0; i < items.arraySize; i++)
            {
                var value = items.GetArrayElementAtIndex(i).managedReferenceValue;
                hasValve |= value is StageValve;
                hasLink |= value is ChoreographyTimeLink;
            }

            if (!hasValve)
                AddItem(items, new StageValve());
            if (!hasLink)
                AddItem(items, (StateItem)Activator.CreateInstance(LinkType));
        }

        private void AddItem(SerializedProperty items, StateItem item)
        {
            var index = items.arraySize;
            items.InsertArrayElementAtIndex(index);
            var element = items.GetArrayElementAtIndex(index);
            element.managedReferenceValue = item;
            element.FindPropertyRelative("owner").objectReferenceValue = this;
        }
    }
}
#endif
