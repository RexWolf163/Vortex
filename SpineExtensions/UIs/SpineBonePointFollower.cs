using System;
using System.Collections.Generic;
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
    /// Управление костями скелета Spine (<see cref="SkeletonGraphic"/>): пока компонент включён, каждая кость списка
    /// <see cref="bindings"/> каждый кадр ставится в мировую точку из своего хранилища (<see cref="IMoveTarget"/>) —
    /// например, кости целей эффектов совмещаются с пешками врагов, кость пола — с землёй под персонажем.
    /// <list type="bullet">
    /// <item>Точки считаются в основном потоке (<c>LateUpdate</c>) и переводятся в пространство скелета; кости
    /// переставляются после применения анимации (<c>UpdateLocal</c> скелета), до расчёта мировых трансформов — дочерние
    /// кости и вложения идут за ними. Анимация позиции такой кости перекрывается; поворот и масштаб — от анимации.</item>
    /// <item>Кости ставятся по порядку списка: родительскую кость ставить раньше дочерней.</item>
    /// <item>Хранилище точку не отдаёт (<c>null</c>) — кость в этом кадре не трогается, стоит в позе анимации.</item>
    /// <item>Точка запаздывает на кадр (считается после обновления скелета в этом кадре).</item>
    /// <item>Кости нет в скелете, хранилище не задано — ошибка в лог один раз на привязку; остальные привязки
    /// работают.</item>
    /// </list>
    /// </summary>
    [TypeInfoBox("Пока компонент включён — каждая кость списка каждый кадр ставится в точку из своего хранилища " +
                 "(IMoveTarget). Точки нет — кость в позе анимации.")]
    public class SpineBonePointFollower : MonoBehaviour
    {
        private const string LogTag = "[SpineBonePointFollower]";

        /// <summary>
        /// Привязка кости к хранилищу точки
        /// </summary>
        [Serializable]
        public sealed class Binding
        {
            [SerializeField, SpineBone(dataField: "spine"), HorizontalGroup, HideLabel, Tooltip("Управляемая кость.")]
            private string bone = string.Empty;

            [SerializeField, ClassFilter(typeof(IDataStorage)), HorizontalGroup, HideLabel,
             Tooltip("Хранилище точки (IMoveTarget).")]
            private MonoBehaviour point;

            /// <summary>Кость текущего скелета; пересчитывается при смене скелета</summary>
            internal Bone Found;

            /// <summary>Скелет, в котором найдена <see cref="Found"/></summary>
            internal Skeleton FoundIn;

            /// <summary>Точка в пространстве скелета есть</summary>
            internal bool Has;

            /// <summary>Точка в пространстве скелета</summary>
            internal Vector2 Target;

            /// <summary>Ошибка настройки уже в логе</summary>
            internal bool Logged;

            /// <summary>Имя управляемой кости</summary>
            public string Bone => bone;

            /// <summary>Хранилище точки</summary>
            public MonoBehaviour Point => point;
        }

        [SerializeField, Required] private SkeletonGraphic spine;

        [SerializeField, ListDrawerSettings(DraggableItems = true), Tooltip("Кости и хранилища их точек.")]
        private List<Binding> bindings = new List<Binding>();

        /// <summary>Привязки костей — по порядку постановки</summary>
        public IReadOnlyList<Binding> Bindings => bindings;

        private void OnEnable()
        {
            spine.UpdateLocal += OnUpdateLocal;
            Capture();
        }

        private void OnDisable()
        {
            spine.UpdateLocal -= OnUpdateLocal;
            foreach (var binding in bindings)
                binding.Has = false;
        }

        private void LateUpdate() => Capture();

        /// <summary>Точки из хранилищ — в пространство скелета (вершины SkeletonGraphic: скелет × масштаб + сдвиг)</summary>
        private void Capture()
        {
            var scale = spine.MeshScale;
            foreach (var binding in bindings)
            {
                binding.Has = false;
                if (binding.Point is not IDataStorage storage)
                {
                    LogOnce(binding, "хранилище точки не задано или не IDataStorage");
                    continue;
                }

                var target = storage.GetData<IMoveTarget>();
                if (target == null || Mathf.Approximately(scale, 0f))
                    continue;

                var local = (Vector2)spine.transform.InverseTransformPoint(target.WorldPosition);
                binding.Target = (local - spine.MeshOffset) / scale;
                binding.Has = true;
            }
        }

        /// <summary>
        /// После применения анимации: позиции костей — точки, переведённые в пространство родителя. Только данные
        /// скелета — без обращений к Unity
        /// </summary>
        private void OnUpdateLocal(ISkeletonRenderer renderer)
        {
            foreach (var binding in bindings)
            {
                if (!binding.Has)
                    continue;
                var found = FindBone(binding);
                if (found == null)
                    continue;

                var pose = found.Pose;
                pose.WorldToParent(binding.Target.x, binding.Target.y, out var x, out var y);
                pose.X = x;
                pose.Y = y;
            }
        }

        private Bone FindBone(Binding binding)
        {
            var skeleton = spine.Skeleton;
            if (skeleton == null)
                return null;
            if (binding.Found != null && ReferenceEquals(binding.FoundIn, skeleton))
                return binding.Found;

            binding.FoundIn = skeleton;
            binding.Found = string.IsNullOrEmpty(binding.Bone) ? null : skeleton.FindBone(binding.Bone);
            if (binding.Found == null)
                LogOnce(binding, $"кости «{binding.Bone}» нет в скелете");
            return binding.Found;
        }

        private void LogOnce(Binding binding, string reason)
        {
            if (binding.Logged)
                return;
            binding.Logged = true;
            Debug.LogError($"{LogTag} «{name}»: {reason}.", this);
        }
    }
}
