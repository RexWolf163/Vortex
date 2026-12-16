#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace Vortex.Unity.ConditionsLogic.Inspector
{
    /// <summary>
    /// Подменяет выбор типа на кнопке «+» у любого <c>[SerializeReference]</c>-списка условий (массив или
    /// <c>List</c> наследников <see cref="Vortex.Core.ConditionsLogic.Model.ConditionLogic"/>) на дерево
    /// <see cref="ConditionTypeMenu"/>: типы сгруппированы по родителю, группы раскрываются.
    ///
    /// Атрибут добавляется здесь, а не на поля: так меню получают и списки вне пакета (квестовые группы, переключатели
    /// по условиям) без правки их кода. Поле с собственным <see cref="ValueDropdownAttribute"/> не трогается.
    /// Элементы списка рисуются как обычно — смена типа уже добавленного элемента идёт штатным выбором Odin.
    /// </summary>
    public class ConditionListDropdownProcessor : OdinAttributeProcessor
    {
        private const string ItemsGetter =
            "@Vortex.Unity.ConditionsLogic.Inspector.ConditionTypeMenu.Items($property)";

        public override bool CanProcessSelfAttributes(InspectorProperty property) =>
            ConditionTypeMenu.GetElementType(property.Info.TypeOfValue) != null
            && property.Info.GetMemberInfo()?.IsDefined(typeof(SerializeReference), true) == true;

        public override void ProcessSelfAttributes(InspectorProperty property, List<Attribute> attributes)
        {
            foreach (var attribute in attributes)
                if (attribute is ValueDropdownAttribute)
                    return;

            attributes.Add(new ValueDropdownAttribute(ItemsGetter)
            {
                DrawDropdownForListElements = false,
                ExpandAllMenuItems = false,
                NumberOfItemsBeforeEnablingSearch = 0,
                DropdownTitle = "Условие"
            });
        }
    }
}
#endif
