#if UNITY_EDITOR
using Sirenix.OdinInspector;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Character.Abstractions
{
    /// <summary>
    /// Редакторная часть расширения пресета: заголовок раскладушки и описание над полями. Данные не меняет.
    /// </summary>
    /// <remarks>
    /// Форму класса проверяет пресет. Свои данные наследник проверяет сам: реализует <c>ISelfCheck</c>, и пресет
    /// добавит его замечания к своим. Интерфейс есть только в редакторе: реализовать его внутри
    /// <c>#if UNITY_EDITOR</c>, иначе не соберётся игра.
    /// </remarks>
    [HideReferenceObjectPicker, ClassLabel("$ExtensionTitle")]
    public abstract partial class CharacterPresetExtension
    {
        /// <summary>Заголовок раскладушки расширения в инспекторе — имя его типа</summary>
        protected string ExtensionTitle => GetType().Name;

        /// <summary>Описание расширения над его полями</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }
    }
}
#endif
