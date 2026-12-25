using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Unity.UI.Misc;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Точка одной цели последнего применения бойца — для кости цели эффектов с номером (<c>target_N</c>): хранилище,
    /// отдающее себя по типу <see cref="IMoveTarget"/>. Позиция считается при каждом чтении.
    /// <list type="bullet">
    /// <item>Цель — <see cref="target"/>-я по порядку среди целей, чьи пешки стоят на поле (точки пола —
    /// <see cref="BattleShowBus.GetTargetFloorPoints"/>), по кругу: номер больше числа целей — остаток от деления. При
    /// одной цели все кости стоят на ней.</item>
    /// <item>Целей на поле нет, последнее применение не этого бойца — точка не отдаётся (<see cref="GetData{T}"/> —
    /// <c>null</c>): кость остаётся в позе анимации.</item>
    /// <item>Размещение (<see cref="Place"/>) — сдвиг от точки цели по правилу (<see cref="ITargetPlacement"/>),
    /// выбранный один раз и действующий до конца текущего применения. Новое применение бойца — снова ровно в точке
    /// цели, пока эффект его не разместит. Сдвиг — в единицах корневой канвы; X у пешки противника зеркалится.</item>
    /// </list>
    /// </summary>
    public class PawnTargetPointSource : DataStorageView<PawnShowData>, IDataStorage, IMoveTarget
    {
        [SerializeField, Min(0), InfoBox("$GetInfo")]
        [Tooltip("Номер цели по порядку, с 0; больше числа целей — по кругу.")]
        private int target;

        /// <summary>Номер стороны игрока: её пешки смотрят вправо, остальные — влево</summary>
        private const int PlayerSide = 0;

        /// <summary>Точки целей текущего чтения — без выделения памяти на каждый кадр</summary>
        private readonly List<Transform> _targets = new();

        /// <summary>Сдвиг от точки цели, единицы канвы, вперёд — +X</summary>
        private Vector2 _offset;

        /// <summary>Применение, для которого выбран сдвиг; сдвига нет — <c>null</c></summary>
        private AbilityShow _placedFor;

        /// <summary>Ошибка «нет канвы» уже в логе</summary>
        private bool _noCanvasLogged;

        /// <summary>Номер цели по порядку, с 0</summary>
        public int Target
        {
            get => target;
            set => target = Mathf.Max(0, value);
        }

        /// <inheritdoc />
        public Vector3 WorldPosition => TryGetPosition(out var position) ? position : transform.position;

        /// <summary>
        /// Ссылка не пересоздаётся — событие не поднимается
        /// </summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <summary>
        /// Отдаёт себя по типу <see cref="IMoveTarget"/>, если цель на поле есть; иначе и для других типов — <c>null</c>
        /// </summary>
        public T GetData<T>() where T : class =>
            typeof(T) == typeof(IMoveTarget) && TryGetTargetPoint(out _) ? this as T : null;

        /// <summary>
        /// Разместить точку по правилу для текущего применения бойца: сдвиг выбирается сейчас и держится до следующего
        /// применения. Применения бойца нет — сдвиг сбрасывается
        /// </summary>
        public void Place(ITargetPlacement placement)
        {
            var show = Data == null ? null : BattleShowBus.GetShow(Data.Pawn);
            if (show == null || placement == null)
            {
                _placedFor = null;
                return;
            }

            _offset = placement.Roll();
            _placedFor = show;
        }

        protected override void DeInit()
        {
            _placedFor = null;
            base.DeInit();
        }

        protected override void OnDataUpdated()
        {
        }

        /// <summary>Позиция: точка цели плюс сдвиг текущего применения; цели нет — <c>false</c></summary>
        private bool TryGetPosition(out Vector3 position)
        {
            if (!TryGetTargetPoint(out position))
                return false;
            if (_placedFor == null || _placedFor != BattleShowBus.GetShow(Data.Pawn))
                return true;

            var scale = CanvasScale();
            var forward = BattleBus.Data.Index.GetByPawn(Data.Pawn).Side == PlayerSide ? 1f : -1f;
            position += new Vector3(_offset.x * forward * scale.x, _offset.y * scale.y, 0f);
            return true;
        }

        /// <summary>Точка пола цели этого номера (по кругу); целей на поле нет — <c>false</c></summary>
        private bool TryGetTargetPoint(out Vector3 point)
        {
            point = Vector3.zero;
            if (Data == null)
                return false;
            _targets.Clear();
            BattleShowBus.GetTargetFloorPoints(Data.Pawn, _targets);
            if (_targets.Count == 0)
                return false;
            point = _targets[target % _targets.Count].position;
            return true;
        }

        /// <summary>Масштаб единицы корневой канвы в мире; канвы нет — ошибка в лог один раз, масштаб 1</summary>
        private Vector2 CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var scale = canvas.rootCanvas.transform.lossyScale;
                return new Vector2(scale.x, scale.y);
            }

            if (!_noCanvasLogged)
            {
                _noCanvasLogged = true;
                Debug.LogError($"[PawnTargetPointSource] «{name}»: над источником нет канвы — сдвиг в мировых единицах.", this);
            }

            return Vector2.one;
        }

        private string GetInfo() =>
            $"Цель №{target} последнего применения бойца (с 0, по кругу): пол под её пешкой. Сдвиг задаёт эффект " +
            "при запуске (VfxTargetTuning) и держит до следующего применения. Целей на поле нет — точка не отдаётся.";
    }
}
