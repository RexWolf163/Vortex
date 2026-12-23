using System;
using Sirenix.OdinInspector;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Элемент слота расширений конфига боя: данные пакетов выше (например, список ИИ с весами), которые проект держит
    /// в ассете настроек боя. Хранится в списке поля <c>[SerializeReference]</c>. Бой расширения не вызывает и не
    /// толкует — только отдаёт по типу; точки вызова у них нет.
    /// </summary>
    /// <remarks>
    /// Требования к наследнику:
    /// <list type="bullet">
    ///   <item>свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров;</item>
    ///   <item>тип хранится в данных по сборке, пространству имён и имени класса: переименование и перенос — только с
    ///   <c>[MovedFrom]</c>, иначе элемент станет пустым; пометка <c>[Preserve]</c> — страховка от вырезания кода под
    ///   IL2CPP.</item>
    /// </list>
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$ExtensionTitle")]
    public abstract partial class BattleConfigExtension
    {
        /// <summary>Конструктор наследника</summary>
        protected BattleConfigExtension()
        {
        }

        /// <summary>Что настраивает расширение — для инспектора настроек боя</summary>
        public abstract string Description { get; }
    }
}
