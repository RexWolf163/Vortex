using System;

namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Набор кнопок указателя (<see cref="ClickButton"/>) — фильтр <see cref="AdvancedButton"/>: какие кнопки она
    /// учитывает. Бит значения — <c>1 &lt;&lt; (int)ClickButton</c>
    /// </summary>
    [Flags]
    public enum ClickButtonMask
    {
        /// <summary>Ни одной кнопки</summary>
        None = 0,

        /// <summary>ЛКМ</summary>
        Left = 1 << (int)ClickButton.Left,

        /// <summary>ПКМ</summary>
        Right = 1 << (int)ClickButton.Right,
    }
}
