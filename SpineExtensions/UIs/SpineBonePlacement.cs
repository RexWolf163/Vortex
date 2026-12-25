using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Unity.EditorTools.Attributes;
using Random = UnityEngine.Random;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Как кость следует за точкой
    /// </summary>
    public enum SpineBoneMode
    {
        /// <summary>Кость ставится в точку; поворот и масштаб — от анимации</summary>
        Place = 0,

        /// <summary>
        /// Кость остаётся на месте, поворачивается к точке и растягивается до неё по своей длине — то, что движется
        /// вдоль кости (снаряд), долетает ровно до точки. Кость — с обычным наследованием поворота и масштаба
        /// </summary>
        Aim = 1,
    }

    /// <summary>
    /// Привязки костей эффекта: на объекте эффекта слоя хореографии рядом с его последовательностью Spine. Включение
    /// слоя — каждая кость списка (<see cref="rules"/>) идёт за своей точкой, пока анимация эффекта на канале.
    /// <list type="bullet">
    /// <item>Точка — хранилище (<see cref="IMoveTarget"/>): место на префабе, пол, цель. Читается каждый кадр — движется
    /// точка, движется и кость.</item>
    /// <item>Сдвиг от точки — смещение плюс случайная точка эллипса; выбирается один раз при запуске эффекта.</item>
    /// <item>Кости ставит <see cref="SpineBonePointFollower"/> скелета, по порядку списка: родительскую кость — раньше
    /// дочерней. Его на скелете нет — ошибка в лог, кости стоят как в анимации.</item>
    /// <item>Слой выключен раньше, чем кончилась анимация, — кости держатся, пока она не уйдёт с канала.</item>
    /// <item>Этап точки не держит.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(SpineSequence))]
    public sealed class SpineBonePlacement : ChoreographyStageItem
    {
        /// <summary>
        /// Привязка одной кости
        /// </summary>
        [Serializable]
        public sealed class Rule
        {
            [SerializeField, SpineBone(dataField: "spine"), Tooltip("Кость, которую ведёт эффект.")]
            private string bone = string.Empty;

            [SerializeField, ClassFilter(typeof(IDataStorage)), Tooltip("Хранилище точки (IMoveTarget).")]
            private MonoBehaviour point;

            [SerializeField, InfoBox("$GetModeInfo")]
            private SpineBoneMode mode;

            [SerializeField, Tooltip("Смещение от точки, единицы канвы. X отражённого скелета зеркалится.")]
            private Vector2 offset;

            [SerializeField, Tooltip("Полуоси эллипса случайного сдвига по X и Y, единицы канвы. 0 — без разброса.")]
            private Vector2 radius;

            /// <summary>Кость, которую ведёт эффект</summary>
            public string Bone => bone;

            /// <summary>Хранилище точки</summary>
            public MonoBehaviour Point => point;

            /// <summary>Как кость следует за точкой</summary>
            public SpineBoneMode Mode => mode;

            /// <summary>Смещение от точки, единицы канвы</summary>
            public Vector2 Offset => offset;

            /// <summary>Полуоси эллипса случайного сдвига, единицы канвы</summary>
            public Vector2 Radius => radius;

            /// <summary>Выбрать сдвиг: смещение плюс случайная точка эллипса, равномерно по его площади</summary>
            internal Vector2 RollOffset()
            {
                var angle = Random.value * Mathf.PI * 2f;
                // Корень доли радиуса — равномерно по площади, а не скученно у центра
                var share = Mathf.Sqrt(Random.value);
                return offset + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y) * share;
            }

            private string GetModeInfo() => mode == SpineBoneMode.Aim
                ? "Кость стоит на месте, поворачивается к точке и растягивается до неё."
                : "Кость ставится в точку.";
        }

        [SerializeField, Required, Tooltip("Скелет, на котором играет эффект.")]
        private SkeletonGraphic spine;

        [SerializeField, ListDrawerSettings(DraggableItems = true)]
        [Tooltip("Кости по порядку постановки: родительская — раньше дочерней.")]
        private List<Rule> rules = new List<Rule>();

        /// <summary>Кости, взятые при включении слоя</summary>
        private readonly List<SpineBoneHold> _holds = new List<SpineBoneHold>();

        /// <summary>Кто ведёт кости скелета; эффект их не взял — <c>null</c></summary>
        private SpineBonePointFollower _follower;

        /// <summary>Привязки костей по порядку</summary>
        public IReadOnlyList<Rule> Rules => rules;

        /// <inheritdoc />
        protected override bool CanHoldStage => false;

        /// <inheritdoc />
        protected override void Begin()
        {
            _follower = spine.GetComponent<SpineBonePointFollower>();
            if (_follower == null || !_follower.isActiveAndEnabled)
            {
                _follower = null;
                Debug.LogError($"[SpineBonePlacement] «{name}»: на скелете «{spine.name}» нет включённого " +
                               $"{nameof(SpineBonePointFollower)} — кости эффекта вести некому.", this);
                return;
            }

            _holds.Clear();
            foreach (var rule in rules)
                _holds.Add(new SpineBoneHold(rule.Bone, rule.Point, rule.Mode, rule.RollOffset()));
            _follower.Hold(_holds);
            // Эффект мог встать на канал раньше: первый кадр — уже с костями на местах
            SpineCompat.ApplyPose(spine);
        }

        /// <inheritdoc />
        protected override void End()
        {
            if (_follower == null)
                return;
            _follower.Release(_holds, GetComponent<SpineSequence>().Channel);
            _follower = null;
        }
    }
}
