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
    /// Точка движения пешки в бою
    /// </summary>
    public enum PawnMovePoint
    {
        /// <summary>
        /// Место покоя — позиция объекта с источником
        /// </summary>
        Idle,

        /// <summary>
        /// Точка начала атаки слота пешки (<see cref="BattleSlot.Start"/>)
        /// </summary>
        Start,

        /// <summary>
        /// Среднее точек атаки слотов целей последнего применения бойца (<see cref="BattleSlot.Target"/>)
        /// </summary>
        Target,

        /// <summary>
        /// Точка врага на полу: среднее мест, где стоят пешки целей последнего применения бойца
        /// (<see cref="BattleSlot.Slot"/>) — сами пешки, а не место атакующего перед ними
        /// </summary>
        Enemy,

        /// <summary>
        /// Земля под пешкой: X и Z — от подвижного объекта пешки, Y — пол её слота (<see cref="BattleSlot.Slot"/>).
        /// Пешка взлетает или уходит за край экрана — точка остаётся на земле под ней
        /// </summary>
        Floor,
    }

    /// <summary>
    /// Источник точки движения пешки для хореографии (<c>MoveToPoint.Point</c>): хранилище, отдающее себя по типу
    /// <see cref="IMoveTarget"/>. Позиция считается при каждом чтении — исполнитель читает её каждый кадр, поэтому цели,
    /// выведенные уже после начала движения, подхватываются на ходу.
    /// <list type="bullet">
    /// <item><see cref="PawnMovePoint.Idle"/> — позиция объекта с источником: его ставят в место покоя пешки рядом с
    /// подвижным контейнером, не внутри него (иначе точка уезжает вместе с пешкой).</item>
    /// <item><see cref="PawnMovePoint.Start"/> — точка начала атаки слота бойца из хранилища
    /// (<see cref="BattleShowBus.GetStartPoint"/>).</item>
    /// <item><see cref="PawnMovePoint.Target"/> — среднее точек атаки слотов целей последнего применения бойца
    /// (<see cref="BattleShowBus.GetTargetPoints"/>). Только чтение: цели выводит поле по
    /// <see cref="BattleShowBus.OnAttackStarted"/>; цель игрока до вывода в слот точки не имеет.</item>
    /// <item>Точки нет (нет бойца, последнее применение не его, ни одной цели в слоте) — место покоя.</item>
    /// <item><see cref="PawnMovePoint.Enemy"/> — среднее точек пола целей последнего применения бойца, где стоят их пешки
    /// (<see cref="BattleShowBus.GetTargetFloorPoints"/>). Целей на поле нет — хранилище точку не отдаёт
    /// (<see cref="GetData{T}"/> — <c>null</c>): потребитель сам решает, что делать без точки (например, кость Spine
    /// остаётся в позе анимации).</item>
    /// <item><see cref="PawnMovePoint.Floor"/> — земля под пешкой: X и Z от <see cref="follow"/> (подвижный объект
    /// пешки, который двигает хореография), Y — пол слота бойца (<see cref="BattleShowBus.GetFloorPoint"/>). Пешки нет
    /// в слоте — точка не отдаётся (<see cref="GetData{T}"/> — <c>null</c>); <see cref="follow"/> не задан — ошибка в лог
    /// один раз, точка не отдаётся.</item>
    /// <item>Над краем экрана (<see cref="aboveScreen"/>) — X и Z от точки режима, Y — верхний край корневой канвы плюс
    /// запас (<see cref="screenMargin"/>, в единицах канвы): например, взлёт пешки за верх экрана и падение оттуда. Канвы
    /// над источником нет — ошибка в лог один раз, точка режима без сдвига.</item>
    /// </list>
    /// </summary>
    public class PawnMovePointSource : DataStorageView<PawnShowData>, IDataStorage, IMoveTarget
    {
        [SerializeField, InfoBox("$GetPointInfo")]
        private PawnMovePoint point;

        [SerializeField, ShowIf(nameof(point), PawnMovePoint.Floor), Required,
         Tooltip("Подвижный объект пешки, под которым ищется земля: X и Z точки — от него (обычно цель ChoreographyMover).")]
        private Transform follow;

        [SerializeField, Tooltip("Над верхним краем экрана: X — от точки режима, Y — верхний край корневой канвы плюс запас.")]
        private bool aboveScreen;

        [SerializeField, Min(0), ShowIf(nameof(aboveScreen)), Tooltip("Запас над верхним краем, единицы канвы.")]
        private float screenMargin = 50f;

        /// <summary>
        /// Углы корневой канвы текущего чтения — без выделения памяти на каждый кадр
        /// </summary>
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>
        /// Ошибка «нет канвы» уже в логе
        /// </summary>
        private bool _noCanvasLogged;

        /// <summary>
        /// Ошибка «не задан подвижный объект для земли под пешкой» уже в логе
        /// </summary>
        private bool _noFollowLogged;

        /// <summary>
        /// Точки целей текущего чтения — без выделения памяти на каждый кадр
        /// </summary>
        private readonly List<Transform> _targets = new();

        /// <inheritdoc />
        public Vector3 WorldPosition => aboveScreen ? AboveScreen(PointPosition()) : PointPosition();

        /// <summary>
        /// Позиция точки режима, без сдвига за край экрана; бойца нет — место покоя
        /// </summary>
        private Vector3 PointPosition()
        {
            if (Data == null)
                return transform.position;
            switch (point)
            {
                case PawnMovePoint.Start:
                    var start = BattleShowBus.GetStartPoint(Data.Pawn);
                    if (start != null)
                        return start.position;
                    break;
                case PawnMovePoint.Target:
                    if (TryGetTargetsCenter(false, out var center))
                        return center;
                    break;
                case PawnMovePoint.Enemy:
                    if (TryGetTargetsCenter(true, out var enemy))
                        return enemy;
                    break;
                case PawnMovePoint.Floor:
                    if (TryGetFloorUnder(out var floor))
                        return floor;
                    break;
            }

            return transform.position;
        }

        /// <summary>
        /// Ссылка не пересоздаётся — событие не поднимается
        /// </summary>
        public event Action OnUpdateLink
        {
            add { }
            remove { }
        }

        /// <summary>
        /// Отдаёт себя по типу <see cref="IMoveTarget"/>; другие типы — <c>null</c>. Режим
        /// <see cref="PawnMovePoint.Enemy"/> без целей на поле, режим <see cref="PawnMovePoint.Floor"/> без пешки в слоте —
        /// <c>null</c>
        /// </summary>
        public T GetData<T>() where T : class
        {
            if (typeof(T) != typeof(IMoveTarget))
                return null;
            if (point == PawnMovePoint.Enemy && !TryGetTargetsCenter(true, out _))
                return null;
            if (point == PawnMovePoint.Floor && !TryGetFloorUnder(out _))
                return null;
            return this as T;
        }

        /// <summary>
        /// Земля под пешкой: X и Z — от <see cref="follow"/>, Y — пол слота бойца. Пешки нет в слоте — <c>false</c>;
        /// <see cref="follow"/> не задан — ошибка в лог один раз и <c>false</c>
        /// </summary>
        private bool TryGetFloorUnder(out Vector3 position)
        {
            position = Vector3.zero;
            if (follow == null)
            {
                if (!_noFollowLogged)
                {
                    _noFollowLogged = true;
                    Debug.LogError($"[PawnMovePointSource] «{name}»: не задан подвижный объект пешки — земли под ней нет.", this);
                }

                return false;
            }

            var floor = Data == null ? null : BattleShowBus.GetFloorPoint(Data.Pawn);
            if (floor == null)
                return false;
            position = follow.position;
            position.y = floor.position.y;
            return true;
        }

        /// <summary>
        /// Точка над верхним краем корневой канвы: Y — край плюс запас, X и Z — от <paramref name="position"/>. Канвы нет —
        /// ошибка в лог один раз, позиция без сдвига
        /// </summary>
        private Vector3 AboveScreen(Vector3 position)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                if (!_noCanvasLogged)
                {
                    _noCanvasLogged = true;
                    Debug.LogError($"[PawnMovePointSource] «{name}»: над источником нет канвы — точка без сдвига за край экрана.", this);
                }

                return position;
            }

            var root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(_corners);
            // Углы: 0 — левый нижний, 1 — левый верхний
            position.y = _corners[1].y + screenMargin * root.lossyScale.y;
            return position;
        }

        protected override void OnDataUpdated()
        {
        }

        /// <summary>
        /// Среднее точек целей: точек атаки их слотов или (<paramref name="floorPoints"/>) точек пола, где стоят их пешки;
        /// ни одной — <c>false</c>
        /// </summary>
        private bool TryGetTargetsCenter(bool floorPoints, out Vector3 center)
        {
            center = Vector3.zero;
            if (Data == null)
                return false;
            _targets.Clear();
            if (floorPoints)
                BattleShowBus.GetTargetFloorPoints(Data.Pawn, _targets);
            else
                BattleShowBus.GetTargetPoints(Data.Pawn, _targets);
            if (_targets.Count == 0)
                return false;
            foreach (var target in _targets)
                center += target.position;
            center /= _targets.Count;
            return true;
        }

        private string GetPointInfo() => (point switch
        {
            PawnMovePoint.Idle => "Место покоя: позиция этого объекта. Ставить рядом с подвижным контейнером, не внутри.",
            PawnMovePoint.Start => "Точка начала атаки слота пешки; нет — место покоя (позиция этого объекта).",
            PawnMovePoint.Target => "Среднее точек атаки слотов целей последнего применения бойца; целей в слотах нет — " +
                                    "место покоя. Цели выводит поле в начале атаки, источник их только читает.",
            PawnMovePoint.Enemy => "Точка врага на полу: среднее мест, где стоят пешки целей последнего применения " +
                                   "бойца. Целей на поле нет — точка не отдаётся (кость Spine остаётся в позе анимации).",
            PawnMovePoint.Floor => "Земля под пешкой: X и Z — от подвижного объекта пешки (Follow), Y — пол её слота. " +
                                   "Пешки нет в слоте — точка не отдаётся (кость Spine остаётся в позе анимации).",
            _ => string.Empty
        }) + (aboveScreen ? " Сдвиг: над верхним краем экрана — Y = верх корневой канвы + запас." : string.Empty);
    }
}
