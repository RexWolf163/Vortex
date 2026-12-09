using Naninovel;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.NaniExtensions.Core;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.NaniExtensions.Misc
{
    /// <summary>
    /// Показывает признак «сохранение с позицией допустимо» (<see cref="NaniWrapper.SavePositionAllowed"/>) свитчером:
    /// <see cref="SwitcherState.On"/> — горит, <see cref="SwitcherState.Off"/> — погашен. Вёрстка гейтит им сохранение
    /// во время сцены. В частности, <see cref="SwitcherState.Off"/> — нет ни одной активной простой точки сохранения
    /// (<c>NaniSavePointHandler</c>) или есть хотя бы одна активная инверсная.
    /// </summary>
    /// <remarks>
    /// Признак погашен и вне сцены (плеер не работает), и в окне запуска/восстановления — вторую ось «идёт сцена»
    /// вёрстка складывает отдельным слоем (хендлер работы плеера). Сейв при погашенном признаке идёт по-старому (без
    /// позиции, с точкой отката) — не допустить его во время сцены — ответственность вёрстки.
    /// У признака нет единого события смены, поэтому он сверяется раз в кадр и свитчер переключается только при
    /// изменении. Хендлер должен стоять вне того, что он прячет: выключенный объект перестаёт сверять признак.
    /// </remarks>
    public class NaniSavePositionStateHandler : MonoBehaviour
    {
        [SerializeField, AutoLink, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher stateSwitcher;

        private bool _shown;

        private void OnEnable()
        {
            _shown = Read();
            stateSwitcher.Set(_shown ? SwitcherState.On : SwitcherState.Off);
        }

        private void LateUpdate()
        {
            var allowed = Read();
            if (allowed == _shown)
                return;
            _shown = allowed;
            stateSwitcher.Set(allowed ? SwitcherState.On : SwitcherState.Off);
        }

        // После уничтожения движка (выход из плей-мода) сервисы протухли — признак погашен
        private static bool Read() => Engine.Initialized && NaniWrapper.SavePositionAllowed;
    }
}
