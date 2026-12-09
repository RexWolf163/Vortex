using UnityEngine;
using Vortex.NaniExtensions.Core;

namespace Vortex.NaniExtensions.SaveSystem.Handlers
{
    /// <summary>
    /// Точка сохранения позиции для вёрстки (признак — <see cref="NaniWrapper.SavePositionAllowed"/>).
    /// <list type="bullet">
    /// <item>Простая — пока компонент включён, сохранение может запомнить место в сценарии. Вешается на окна, где
    /// сохранение с позицией допустимо, — диалог и выбор.</item>
    /// <item>Инверсная (<c>invert</c>) — пока компонент включён, сохранение с позицией запрещено, сколько бы простых
    /// точек ни было активно. Вешается на то, что перекрывает сцену и не допускает сохранения с позицией.</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// Ставить на объект, который действительно включается и выключается вместе с окном. Naninovel прячет свои панели
    /// прозрачностью (<c>CanvasGroup</c>), не выключая объект, — хендлер на корне панели остался бы включённым при
    /// скрытом окне. Где ставить хендлер — ответственность вёрстки.
    /// Смена <c>invert</c> у включённого компонента применяется сразу (перерегистрация).
    /// </remarks>
    public sealed class NaniSavePointHandler : MonoBehaviour
    {
        [SerializeField,
         Tooltip("Инверсная точка: пока включена, сохранение с позицией запрещено, даже при активных простых точках.")]
        private bool invert;

        /// <summary>Зарегистрирована ли точка сейчас (компонент включён)</summary>
        private bool _registered;

        private void OnEnable()
        {
            NaniWrapper.AddSavePoint(this, invert);
            _registered = true;
        }

        private void OnDisable()
        {
            NaniWrapper.RemoveSavePoint(this);
            _registered = false;
        }

        // Смена флага в инспекторе у включённой точки: перенести её в нужный набор
        private void OnValidate()
        {
            if (!_registered)
                return;
            NaniWrapper.RemoveSavePoint(this);
            NaniWrapper.AddSavePoint(this, invert);
        }
    }
}
