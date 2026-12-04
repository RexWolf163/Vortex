using UnityEngine;
using Vortex.Unity.CutsceneSystem.Bus;

namespace Vortex.Unity.CutsceneSystem.Handlers
{
    /// <summary>
    /// Точка вызова пропуска катсцены для UI и событий сцены (кнопка, <c>EventFire</c>, <c>UnityEvent</c>):
    /// <see cref="Skip"/> передаёт шине <see cref="CutsceneBus.Skip"/>.
    ///
    /// Показ закрывается на ближайшем проходе оркестратора; идёт загрузка — она отменяется. Катсцена не открыта —
    /// ничего не происходит
    /// </summary>
    public class CutsceneSkipHandler : MonoBehaviour
    {
        /// <summary>
        /// Прервать идущую катсцену досрочно
        /// </summary>
        public void Skip() => CutsceneBus.Skip();
    }
}
