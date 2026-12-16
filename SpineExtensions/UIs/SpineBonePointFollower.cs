using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Управление костью скелета Spine (<see cref="SkeletonGraphic"/>): пока компонент включён, кость <see cref="bone"/>
    /// каждый кадр ставится в мировую точку из хранилища <see cref="point"/> (<see cref="IMoveTarget"/>) — например,
    /// кость цели эффектов совмещается с пешкой врага.
    /// <list type="bullet">
    /// <item>Точка считается в основном потоке (<c>LateUpdate</c>) и переводится в пространство скелета; кость
    /// переставляется после применения анимации (<c>UpdateLocal</c> скелета), до расчёта мировых трансформов — дочерние
    /// кости и вложения идут за ней. Анимация позиции этой кости перекрывается; поворот и масштаб — от анимации.</item>
    /// <item>Хранилище точку не отдаёт (<c>null</c>) — кость в этом кадре не трогается, стоит в позе анимации.</item>
    /// <item>Точка запаздывает на кадр (считается после обновления скелета в этом кадре).</item>
    /// <item>Кости нет в скелете, хранилище не задано — ошибка в лог один раз.</item>
    /// </list>
    /// </summary>
    [TypeInfoBox("Пока компонент включён — кость скелета каждый кадр ставится в точку из хранилища (IMoveTarget). " +
                 "Точки нет — кость в позе анимации.")]
    public class SpineBonePointFollower : MonoBehaviour
    {
        private const string LogTag = "[SpineBonePointFollower]";

        [SerializeField, Required] private SkeletonGraphic spine;

        [SerializeField, SpineBone(dataField: nameof(spine)), Tooltip("Управляемая кость.")]
        private string bone;

        [SerializeField, Required, ClassFilter(typeof(IDataStorage)), Tooltip("Хранилище точки (IMoveTarget).")]
        private MonoBehaviour point;

        /// <summary>Кость текущего скелета; пересчитывается при смене скелета</summary>
        private Bone _bone;

        /// <summary>Скелет, в котором найдена <see cref="_bone"/></summary>
        private Skeleton _boneSkeleton;

        /// <summary>Точка в пространстве скелета есть</summary>
        private bool _has;

        /// <summary>Точка в пространстве скелета</summary>
        private Vector2 _target;

        /// <summary>Ошибка настройки уже в логе</summary>
        private bool _logged;

        private void OnEnable()
        {
            spine.UpdateLocal += OnUpdateLocal;
            Capture();
        }

        private void OnDisable()
        {
            spine.UpdateLocal -= OnUpdateLocal;
            _has = false;
        }

        private void LateUpdate() => Capture();

        /// <summary>Точка из хранилища — в пространство скелета (вершины SkeletonGraphic: скелет × масштаб + сдвиг)</summary>
        private void Capture()
        {
            _has = false;
            if (point is not IDataStorage storage)
            {
                LogOnce("хранилище точки не задано или не IDataStorage");
                return;
            }

            var target = storage.GetData<IMoveTarget>();
            if (target == null)
                return;

            var local = (Vector2)spine.transform.InverseTransformPoint(target.WorldPosition);
            var scale = spine.MeshScale;
            if (Mathf.Approximately(scale, 0f))
                return;
            _target = (local - spine.MeshOffset) / scale;
            _has = true;
        }

        /// <summary>
        /// После применения анимации: позиция кости — точка, переведённая в пространство родителя. Только данные скелета —
        /// без обращений к Unity
        /// </summary>
        private void OnUpdateLocal(ISkeletonRenderer renderer)
        {
            if (!_has)
                return;
            var found = FindBone();
            if (found == null)
                return;

            var pose = found.Pose;
            pose.WorldToParent(_target.x, _target.y, out var x, out var y);
            pose.X = x;
            pose.Y = y;
        }

        private Bone FindBone()
        {
            var skeleton = spine.Skeleton;
            if (skeleton == null)
                return null;
            if (_bone != null && ReferenceEquals(_boneSkeleton, skeleton))
                return _bone;

            _boneSkeleton = skeleton;
            _bone = string.IsNullOrEmpty(bone) ? null : skeleton.FindBone(bone);
            if (_bone == null)
                LogOnce($"кости «{bone}» нет в скелете");
            return _bone;
        }

        private void LogOnce(string reason)
        {
            if (_logged)
                return;
            _logged = true;
            Debug.LogError($"{LogTag} «{name}»: {reason}.", this);
        }
    }
}
