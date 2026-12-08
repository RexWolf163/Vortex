using UnityEngine;
using Vortex.NaniExtensions.Core;

namespace Vortex.NaniExtensions.SaveSystem.Handlers
{
    /// <summary>
    /// Точка сохранения позиции для вёрстки: пока компонент включён, сохранение может запомнить место в сценарии
    /// (признак — <see cref="NaniWrapper.SavePositionAllowed"/>). Вешается на окна, где сохранение с позицией
    /// допустимо, — диалог и выбор. Без настроек.
    /// </summary>
    /// <remarks>
    /// Ставить на объект, который действительно включается и выключается вместе с окном. Naninovel прячет свои панели
    /// прозрачностью (<c>CanvasGroup</c>), не выключая объект, — хендлер на корне панели остался бы включённым при
    /// скрытом окне. Где ставить хендлер — ответственность вёрстки.
    /// </remarks>
    public sealed class NaniSavePointHandler : MonoBehaviour
    {
        private void OnEnable() => NaniWrapper.AddSavePoint(this);

        private void OnDisable() => NaniWrapper.RemoveSavePoint(this);
    }
}
