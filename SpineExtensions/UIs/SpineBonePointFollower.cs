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
    /// Управление костями скелета Spine (<see cref="SkeletonGraphic"/>) — единственный, кто их переставляет:
    /// <list type="bullet">
    /// <item>Постоянные привязки (<see cref="bindings"/>): пока компонент включён, кость каждый кадр ставится в мировую
    /// точку из своего хранилища (<see cref="IMoveTarget"/>) — например, кость цели — под пешку врага, кость пола — на
    /// землю под персонажем.</item>
    /// <item>Привязки эффектов (<see cref="SpineBonePlacement"/>): кость держится, пока играет эффект, затем
    /// возвращается в позу настройки. Кость и в постоянных привязках — на это время ведёт эффект. Одну кость держат два
    /// эффекта — ведёт последний.</item>
    /// <item>Точки считаются в основном потоке (<c>LateUpdate</c>) и переводятся в пространство скелета; кости
    /// переставляются после применения анимации (<c>UpdateLocal</c> скелета), до расчёта мировых трансформов — дочерние
    /// кости и вложения идут за ними. Анимация позиции такой кости перекрывается; поворот и масштаб — от анимации (кроме
    /// <see cref="SpineBoneMode.Aim"/>).</item>
    /// <item>Кости ставятся по порядку списка: родительскую кость ставить раньше дочерней.</item>
    /// <item>Хранилище точку не отдаёт (<c>null</c>) — кость в этом кадре не трогается.</item>
    /// <item>Точка запаздывает на кадр (считается после обновления скелета в этом кадре).</item>
    /// <item>Кости нет в скелете, хранилище не задано — ошибка в лог один раз на привязку; остальные привязки
    /// работают. Необязательной кости (<see cref="Binding.IsOptional"/>) в скелете может не быть.</item>
    /// </list>
    /// </summary>
    [TypeInfoBox("Пока компонент включён — каждая кость списка каждый кадр ставится в точку из своего хранилища " +
                 "(IMoveTarget). Точки нет — кость не трогается. Кости эффектов ведёт этот же компонент — по " +
                 "SpineBonePlacement на объектах эффектов.")]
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

            [SerializeField, LabelText("Необязательная"), InfoBox("$GetOptionalInfo")]
            private bool optional;

            /// <summary>Кость и точка текущего кадра</summary>
            internal readonly SpineBoneState State = new SpineBoneState();

            /// <summary>Имя управляемой кости</summary>
            public string Bone => bone;

            /// <summary>Хранилище точки</summary>
            public MonoBehaviour Point => point;

            /// <summary>Кости в скелете может не быть: тогда привязка ничего не делает, ошибки нет</summary>
            public bool IsOptional => optional;

            private string GetOptionalInfo() => optional
                ? "Кости в скелете нет — привязка молчит."
                : "Кости в скелете нет — ошибка в лог.";
        }

        [SerializeField, Required] private SkeletonGraphic spine;

        [SerializeField, ListDrawerSettings(DraggableItems = true), Tooltip("Кости и хранилища их точек.")]
        private List<Binding> bindings = new List<Binding>();

        /// <summary>Кости, которые держат эффекты, — по порядку постановки; на кость — одна запись</summary>
        private readonly List<SpineBoneHold> _holds = new List<SpineBoneHold>();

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
                binding.State.Has = false;
            for (var i = _holds.Count - 1; i >= 0; i--)
                Drop(i);
        }

        private void LateUpdate() => Capture();

        /// <summary>
        /// Взять кости под управление эффекта. Кость уже держит другой эффект — его запись снимается
        /// </summary>
        /// <param name="holds">Записи костей эффекта, по порядку постановки</param>
        internal void Hold(IReadOnlyList<SpineBoneHold> holds)
        {
            foreach (var hold in holds)
            {
                var old = _holds.FindIndex(other => other.Bone == hold.Bone);
                if (old >= 0)
                    Drop(old);
                _holds.Add(hold);
            }

            Capture();
        }

        /// <summary>
        /// Отпустить кости эффекта, когда его анимация уйдёт со своего канала; канал пуст — сразу
        /// </summary>
        /// <param name="holds">Записи костей эффекта</param>
        /// <param name="channel">Канал (track) эффекта</param>
        internal void Release(IReadOnlyList<SpineBoneHold> holds, int channel)
        {
            var state = SpineCompat.GetAnimationState(spine);
            var entry = state != null ? SpineCompat.GetTrack(state, channel) : null;
            foreach (var hold in holds)
                if (_holds.Contains(hold))
                    hold.ReleaseAfter(entry);
        }

        /// <summary>Снять запись: кость — в позу настройки (её ведёт анимация или постоянная привязка)</summary>
        private void Drop(int index)
        {
            var hold = _holds[index];
            _holds.RemoveAt(index);
            hold.Forget();

            var bone = hold.State.Found;
            if (bone == null || !ReferenceEquals(hold.State.FoundIn, spine.Skeleton))
                return;
            var setup = bone.Data.GetSetupPose();
            var pose = bone.Pose;
            pose.X = setup.X;
            pose.Y = setup.Y;
            if (hold.Mode != SpineBoneMode.Aim)
                return;
            pose.Rotation = setup.Rotation;
            pose.ScaleX = setup.ScaleX;
        }

        /// <summary>Точки из хранилищ — в пространство скелета</summary>
        private void Capture()
        {
            foreach (var binding in bindings)
                Capture(binding.State, binding.Point, Vector2.zero);
            foreach (var hold in _holds)
                Capture(hold.State, hold.Point, hold.Offset);
        }

        /// <summary>
        /// Точка со сдвигом — в пространство скелета (вершины SkeletonGraphic: скелет × масштаб + сдвиг)
        /// </summary>
        /// <param name="bone">Кость, для которой точка</param>
        /// <param name="point">Хранилище точки</param>
        /// <param name="offset">Сдвиг от точки, единицы корневой канвы; X отражённого скелета зеркалится</param>
        private void Capture(SpineBoneState bone, MonoBehaviour point, Vector2 offset)
        {
            bone.Has = false;
            if (point is not IDataStorage storage)
            {
                LogOnce(bone, "хранилище точки не задано или не IDataStorage");
                return;
            }

            var target = storage.GetData<IMoveTarget>();
            var scale = spine.MeshScale;
            if (target == null || Mathf.Approximately(scale, 0f))
                return;

            var position = target.WorldPosition;
            if (offset != Vector2.zero)
            {
                var unit = spine.canvas.rootCanvas.transform.lossyScale;
                position += new Vector3(offset.x * unit.x * Mathf.Sign(spine.transform.lossyScale.x),
                    offset.y * unit.y, 0f);
            }

            var local = (Vector2)spine.transform.InverseTransformPoint(position);
            bone.Target = (local - spine.MeshOffset) / scale;
            bone.Has = true;
        }

        /// <summary>
        /// После применения анимации: позы костей — по точкам, переведённым в пространство родителя. Сначала постоянные
        /// привязки, затем кости эффектов. Только данные скелета — без обращений к Unity
        /// </summary>
        private void OnUpdateLocal(ISkeletonRenderer renderer)
        {
            for (var i = _holds.Count - 1; i >= 0; i--)
                if (_holds[i].IsOver)
                    Drop(i);

            foreach (var binding in bindings)
                Apply(binding.State, binding.Bone, binding.IsOptional, SpineBoneMode.Place);
            foreach (var hold in _holds)
                Apply(hold.State, hold.Bone, false, hold.Mode);
        }

        private void Apply(SpineBoneState state, string boneName, bool isOptional, SpineBoneMode mode)
        {
            if (!state.Has)
                return;
            var bone = FindBone(state, boneName, isOptional);
            if (bone == null)
                return;

            // Родителя могла переставить анимация или прошлая привязка этого кадра, а его мировая поза ещё прежняя
            UpdateWorld(bone.Parent);
            var pose = bone.Pose;
            pose.WorldToParent(state.Target.x, state.Target.y, out var x, out var y);
            if (mode == SpineBoneMode.Place)
            {
                pose.X = x;
                pose.Y = y;
                return;
            }

            var direction = new Vector2(x - pose.X, y - pose.Y);
            var length = bone.Data.Length;
            if (length <= 0f)
            {
                LogOnce(state, $"у кости «{boneName}» нет длины — навести её на точку нельзя");
                return;
            }

            pose.Rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            pose.ScaleX = direction.magnitude / length;
        }

        /// <summary>Мировая поза кости и всех над ней — по их нынешним локальным позам</summary>
        private void UpdateWorld(Bone bone)
        {
            if (bone == null)
                return;
            UpdateWorld(bone.Parent);
            bone.AppliedPose.UpdateWorldTransform(spine.Skeleton);
        }

        private Bone FindBone(SpineBoneState state, string boneName, bool isOptional)
        {
            var skeleton = spine.Skeleton;
            if (skeleton == null)
                return null;
            if (ReferenceEquals(state.FoundIn, skeleton))
                return state.Found;

            // У нового скелета мировых поз ещё нет: переводить в них точки нельзя, Spine запишет в кости NaN
            skeleton.UpdateWorldTransform(Spine.Physics.Pose);
            state.FoundIn = skeleton;
            state.Found = string.IsNullOrEmpty(boneName) ? null : skeleton.FindBone(boneName);
            if (state.Found == null && !isOptional)
                LogOnce(state, $"кости «{boneName}» нет в скелете");
            return state.Found;
        }

        private void LogOnce(SpineBoneState state, string reason)
        {
            if (state.Logged)
                return;
            state.Logged = true;
            Debug.LogError($"{LogTag} «{name}»: {reason}.", this);
        }
    }

    /// <summary>Кость под управлением <see cref="SpineBonePointFollower"/> и её точка в текущем кадре</summary>
    internal sealed class SpineBoneState
    {
        /// <summary>Кость текущего скелета; нет в нём — <c>null</c>. Пересчитывается при смене скелета</summary>
        internal Bone Found;

        /// <summary>Скелет, в котором искали <see cref="Found"/></summary>
        internal Skeleton FoundIn;

        /// <summary>Точка в пространстве скелета есть</summary>
        internal bool Has;

        /// <summary>Точка в пространстве скелета</summary>
        internal Vector2 Target;

        /// <summary>Ошибка настройки уже в логе</summary>
        internal bool Logged;
    }

    /// <summary>
    /// Кость, которую держит эффект: точка, выбранный при запуске сдвиг и момент, когда её отпустить
    /// </summary>
    internal sealed class SpineBoneHold
    {
        /// <summary>Анимация эффекта, по уходу которой кость отпускается; не ждём — <c>null</c></summary>
        private TrackEntry _entry;

        internal SpineBoneHold(string bone, MonoBehaviour point, SpineBoneMode mode, Vector2 offset)
        {
            Bone = bone;
            Point = point;
            Mode = mode;
            Offset = offset;
        }

        internal string Bone { get; }

        /// <summary>Хранилище точки</summary>
        internal MonoBehaviour Point { get; }

        internal SpineBoneMode Mode { get; }

        /// <summary>Сдвиг от точки, единицы канвы</summary>
        internal Vector2 Offset { get; }

        /// <summary>Эффект кончился — кость пора отпустить</summary>
        internal bool IsOver { get; private set; }

        internal readonly SpineBoneState State = new SpineBoneState();

        /// <summary>Отпустить кость, когда анимация уйдёт с канала (вместе с переходом к следующей)</summary>
        /// <param name="entry">Анимация на канале эффекта; пусто или очистка канала — отпустить сразу</param>
        internal void ReleaseAfter(TrackEntry entry)
        {
            if (entry == null || entry.IsEmptyAnimation)
            {
                IsOver = true;
                return;
            }

            _entry = entry;
            entry.Dispose += OnDisposed;
        }

        /// <summary>Больше не ждать конца анимации</summary>
        internal void Forget()
        {
            if (_entry == null)
                return;
            _entry.Dispose -= OnDisposed;
            _entry = null;
        }

        private void OnDisposed(TrackEntry entry)
        {
            Forget();
            IsOver = true;
        }
    }
}
