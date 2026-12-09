using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Медленная прокрутка карусели-слейва с постоянной скоростью и, если задан мастер, следование за ним с сохранением
    /// накопленной разницы: каждый кадр слейв сдвигается на дрейф (<c>speed × dt</c>) и на приращение мастера с
    /// прошлого кадра, умноженное на коэффициент следования. Позицию ставит через <see cref="UICarousel.SetScroll"/>:
    /// цель и фокус слейва — ближайший к центру экземпляр.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Слейв задумывается зацикленным и без свайпа (<c>swipe</c> выключен): без цикла дрейф упирается в край полосы и
    /// встаёт. Команды слейву (<c>ScrollTo</c>, <c>Next</c>, <c>Prev</c>) хэндлер перебивает на ближайшем кадре.
    /// </para>
    /// <para>
    /// Мастер может быть и не зацикленным. Приращение мастера берётся по кратчайшей дуге его периода, поэтому прыжок его
    /// точки прокрутки через шов цикла слейв не дёргает. Движение мастера читается в <c>LateUpdate</c> — после его
    /// твина и свайпа этого кадра. Пока хэндлер выключен, движения мастера не копятся: после включения слейв следует за
    /// ним с текущей точки.
    /// </para>
    /// <para>
    /// Нулевой сдвиг за кадр (пауза на игровом времени, мастер стоит, скорость 0) слейв не трогает.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CarouselDriftHandler : MonoBehaviour
    {
        [SerializeField, AutoLink, Tooltip("Карусель, которую двигает хэндлер. Зацикленная, со свайпом выключенным.")]
        private UICarousel slave;

        [SerializeField, Tooltip("Карусель-мастер, за сдвигами которой следует слейв. Пусто — только дрейф.")]
        private UICarousel master;

        [SerializeField,
         Tooltip("Скорость дрейфа, единиц полосы в секунду. Плюс — полоса едет к началу: по горизонтали влево, по " +
                 "вертикали вверх; минус — обратно.")]
        private float speed = 20f;

        [SerializeField,
         Tooltip("Коэффициент следования за мастером: сдвиг слейва = сдвиг мастера × коэффициент (в единицах полосы). " +
                 "1 — один к одному, 0 — не следовать, отрицательный — навстречу.")]
        private float masterFactor = 1f;

        [SerializeField,
         Tooltip("Реальное время: дрейф идёт и на паузе (Time.timeScale = 0). Выключено — игровое время.")]
        private bool unscaledTime;

        /// <summary>Точка мастера на прошлом кадре снята: есть от чего считать приращение.</summary>
        private bool _masterTracked;

        private float _lastMasterScroll;
        private bool _cyclicWarned;

        private void OnEnable() => _masterTracked = false;

        private void LateUpdate()
        {
            if (slave == null || !slave.IsBuilt)
                return;

            if (ReferenceEquals(master, slave))
            {
                LogError("Master is the slave itself — disabled");
                enabled = false;
                return;
            }

            if (!slave.IsCyclic && !_cyclicWarned)
            {
                _cyclicWarned = true;
                LogError("Slave is not cyclic — the drift stops at the edge of the strip");
            }

            var shift = speed * (unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
            shift += MasterShift() * masterFactor;
            if (shift == 0f)
                return;

            slave.SetScroll(slave.Scroll + shift);
        }

        /// <summary>
        /// Приращение точки прокрутки мастера с прошлого кадра; у зацикленного — по кратчайшей дуге периода. Первый
        /// кадр после включения или появления мастера — 0.
        /// </summary>
        private float MasterShift()
        {
            if (master == null || !master.IsBuilt)
            {
                _masterTracked = false;
                return 0f;
            }

            var current = master.Scroll;
            if (!_masterTracked)
            {
                _masterTracked = true;
                _lastMasterScroll = current;
                return 0f;
            }

            var period = master.IsCyclic ? master.StripLength : 0f;
            var delta = CarouselController.Wrap(current - _lastMasterScroll, period);
            _lastMasterScroll = current;
            return delta;
        }

        private void LogError(string message) => Debug.LogError($"[CarouselDriftHandler] {message} ({name})", this);
    }
}
