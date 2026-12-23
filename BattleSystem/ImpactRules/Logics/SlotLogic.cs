using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Шаг поведения в слоте пресета (черты, способности): ключ импорта, виды обращения, на которые логика отвечает в
    /// капсуле (данные — выбор из каталога видов), приоритет реакции, понимаемые типы источника и целей, описание.
    /// Реакция ли логика, решает список, в котором она стоит. Хранится в слот-списке полем <c>[SerializeReference]</c>.
    /// Выбора логик по виду и изменяемого состояния здесь нет.
    /// </summary>
    /// <remarks>
    /// Требования к наследнику:
    /// <list type="bullet">
    ///   <item>свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров;</item>
    ///   <item>тип хранится в данных по сборке, пространству имён и имени класса: переименование и перенос — только с
    ///   <c>[MovedFrom]</c>; пометка <c>[Preserve]</c> — страховка от вырезания кода под IL2CPP;</item>
    ///   <item>без изменяемого состояния: логика общая для всех носителей пресета, поля настройки в игре не меняются.</item>
    /// </list>
    /// Приоритет реакции хранится числом: диапазоны шкалы — подсказка для выбора исходного значения, не рамка.
    /// Стабильного id слота нет: в пределах сессии слот задаёт ссылка на экземпляр логики.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$SlotTitle")]
    public abstract partial class SlotLogic
    {
        [SerializeField, Tooltip("Ключ логики для импорта баланса. Пусто — логика добавлена вручную.")]
        private string key;

        [SerializeField, ValueDropdown("@CallKindOptions()", IsUniqueList = true),
         Tooltip("Виды обращения, на которые логика отвечает в капсуле, — из каталога видов в настройках основы.")]
        private List<string> answeredKinds = new();

        [SerializeField, ShowIf("@IsReactionLogic() || priority != 0"),
         ValueDropdown("@PriorityOptions()", AppendNextDrawer = true, DisableGUIInAppendedDrawer = false),
         SuffixLabel("@PriorityBandLabel()", true),
         InfoBox("@PriorityWarning()", InfoMessageType.Warning, "@HasPriorityWarning()"),
         Tooltip("Приоритет реакции: больше — раньше. Кнопка задаёт значение ряда шкалы, число можно поправить.")]
        private int priority;

        /// <summary>Конструктор наследника</summary>
        protected SlotLogic()
        {
        }

        /// <summary>Ключ импорта</summary>
        public string Key => key;

        /// <summary>Приоритет реакции: больше — раньше; у логики без шага реакции не читается</summary>
        public int Priority => priority;

        /// <summary>
        /// Виды обращения, на которые логика отвечает в капсуле, — данные пресета (ключи из каталога видов); сравнение —
        /// порядковое
        /// </summary>
        public IReadOnlyCollection<string> AnsweredKinds => answeredKinds;

        /// <summary>Понимаемый тип источника; null — любой</summary>
        public abstract Type SourceType { get; }

        /// <summary>Понимаемый тип целей; null — любой</summary>
        public abstract Type TargetType { get; }

        /// <summary>Описание настройки логики для инспектора; читает только сериализуемые поля</summary>
        public abstract string Description { get; }
    }
}
