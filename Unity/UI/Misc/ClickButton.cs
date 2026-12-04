namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Кнопка указателя, которой фиксируется клик <see cref="AdvancedButton"/> и на которую вешается действие
    /// (<c>UIComponentButton</c>, <c>SetActionComponent</c>). Соответствие кнопкам UGUI
    /// (<see cref="UnityEngine.EventSystems.PointerEventData.InputButton"/>): <see cref="Left"/> — Left,
    /// <see cref="Right"/> — Right. Остальные кнопки UGUI <see cref="AdvancedButton"/> не принимает
    /// </summary>
    public enum ClickButton
    {
        /// <summary>ЛКМ (основной клик, <see cref="AdvancedButton.OnClick"/>); у виртуального курсора — BaseClick</summary>
        Left,

        /// <summary>ПКМ (альтернативный клик, <see cref="AdvancedButton.OnAltClick"/>); у виртуального курсора — ContextClick</summary>
        Right,
    }
}
