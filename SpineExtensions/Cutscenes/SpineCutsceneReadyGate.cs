using Spine.Unity;
using UnityEngine;
using Vortex.Unity.CutsceneSystem.Handlers;
using Vortex.Unity.UI.TweenerSystem;

namespace Vortex.SpineExtensions.Cutscenes
{
    /// <summary>
    /// Плавный вход Spine-катсцены после готовности скелета. Пока данные скелета не разобраны и не прошло заданное
    /// число кадров после разбора, контент скрыт (твинер в начальной точке — например, прозрачность корня 0), а
    /// замок «дальше» шины заперт: команда сценария ждёт, пока катсцена станет видна. Затем твинер идёт вперёд —
    /// контент проявляется — и замок отпускается.
    ///
    /// Разбор данных скелета (<see cref="SkeletonDataAsset.GetSkeletonData"/>) идёт в главном потоке: кадр
    /// разбора остаётся тяжёлым, но приходится на скрытый контент. Если слой скелета ещё не включён, хэндлер
    /// запускает разбор сам. Ассет скелета не назначен — ждёт, пока его назначат.
    ///
    /// Работает один раз за включение. Ставится на корень префаба контента
    /// </summary>
    public class SpineCutsceneReadyGate : MonoBehaviour
    {
        [SerializeField, Tooltip("Хэндлер контента катсцены — через него запирается «дальше».")]
        private CutsceneContentHandler content;

        [SerializeField, Tooltip("Скелет в UI. Задаётся либо он, либо Skeleton Animation.")]
        private SkeletonGraphic skeletonGraphic;

        [SerializeField, Tooltip("Скелет в мире. Задаётся либо он, либо Skeleton Graphic.")]
        private SkeletonAnimation skeletonAnimation;

        [SerializeField, Tooltip("Твинер входа: в начальной точке контент скрыт, вперёд — проявляется. В пресете " +
                                 "не должно быть выключения объекта в начальной точке: скрытый контент обязан " +
                                 "оставаться включённым, иначе скелет не разберётся.")]
        private TweenerHub reveal;

        [SerializeField, Range(0, 10),
         Tooltip("Сколько кадров после разбора скелета контент ещё скрыт — запас на первую отрисовку.")]
        private int frames = 2;

        /// <summary>Ждём готовности: контент скрыт, замок «дальше» заперт</summary>
        private bool _waiting;

        /// <summary>Кадр, в котором данные скелета оказались разобраны; -1 — ещё нет</summary>
        private int _readyFrame;

        private void OnEnable()
        {
            _waiting = true;
            _readyFrame = -1;
            content.Lock(this);
        }

        private void OnDisable()
        {
            _waiting = false;
            content.Unlock(this);
        }

        private void Update()
        {
            if (!_waiting)
                return;

            if (_readyFrame < 0)
            {
                var asset = SpineCutsceneSkeleton.GetDataAsset(skeletonGraphic, skeletonAnimation);
                if (asset == null)
                    return;

                //Уже разобран — вернёт кэш; не разобран — разбор сейчас, пока контент скрыт
                if (asset.GetSkeletonData(false) == null)
                    Debug.LogError($"[SpineCutsceneReadyGate] {name}: skeleton data is not readable — shown as is",
                        this);
                _readyFrame = Time.frameCount;
            }

            if (Time.frameCount - _readyFrame < frames)
                return;

            _waiting = false;
            reveal.Forward();
            content.Unlock(this);
        }
    }
}
