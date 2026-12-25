using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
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
    /// </list>
    /// </summary>
    public class PawnTargetPointSource : DataStorageView<PawnShowData>, IDataStorage, IMoveTarget
    {
        [SerializeField, Min(0), InfoBox("$GetInfo")]
        [Tooltip("Номер цели по порядку, с 0; больше числа целей — по кругу.")]
        private int target;

        /// <summary>Точки целей текущего чтения — без выделения памяти на каждый кадр</summary>
        private readonly List<Transform> _targets = new();

        /// <summary>Номер цели по порядку, с 0</summary>
        public int Target
        {
            get => target;
            set => target = Mathf.Max(0, value);
        }

        /// <inheritdoc />
        public Vector3 WorldPosition => TryGetTargetPoint(out var position) ? position : transform.position;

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

        protected override void OnDataUpdated()
        {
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

        private string GetInfo() =>
            $"Цель №{target} последнего применения бойца (с 0, по кругу): пол под её пешкой. Целей на поле нет — " +
            "точка не отдаётся.";
    }
}
