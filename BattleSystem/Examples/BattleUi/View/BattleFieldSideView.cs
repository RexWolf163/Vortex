using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.AssetCacheSystem.Bus;
using Vortex.Unity.UI.Misc;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;
#if UNITY_EDITOR
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Общая часть сторон поля: пешки участников боя своей стороны (<see cref="Side"/>).
    /// <list type="bullet">
    /// <item>Бой начался или view включился посреди него — пешки всех участников стороны создаются заново, затем
    /// <see cref="OnBuilt"/>. Сборка окончена — отчёт шине показа (<see cref="BattleShowBus.ReportBuilt"/>): до отчётов
    /// обеих сторон в бою никто не действует. Сборка сорвалась — бой уходит в «Отказ». Бой погас или view выключился —
    /// пешки убираются.</item>
    /// <item>Пешка — инстанс префаба из <see cref="BattlePawnIndex"/>; участник боя — в её <see cref="DataStorage"/>
    /// (<see cref="PawnShowData"/>). Префабы удерживаются в <c>AssetCache</c> за этим view до его выключения.</item>
    /// <item>Пешки на поле — в общем слое <see cref="layer"/>, а не в слотах (слоты в раскладке не сортируются).
    /// Выставление в слот — ссылка на хозяина слота (<see cref="PointMaster"/>) в хранилище пешки: она следует за ним
    /// сама (<see cref="PointSlave"/>).</item>
    /// <item>Включённая сторона отдаёт шине показа места своих пешек.</item>
    /// </list>
    /// </summary>
    public abstract class BattleFieldSideView : MonoBehaviour, IPawnPlaces
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        /// <summary>
        /// Общий слой пешек обеих сторон (<see cref="PawnLayerSorter"/>)
        /// </summary>
        [SerializeField] protected Transform layer;

        private readonly Dictionary<ExamplePawn, GameObject> _pawns = new();

        /// <summary>Отмена текущей сборки; пешек нет — <c>null</c></summary>
        private CancellationTokenSource _building;

        /// <summary>Номер стороны боя, пешек которой ставит view</summary>
        protected abstract int Side { get; }

        /// <summary>Слоты стороны</summary>
        protected abstract IReadOnlyList<BattleSlot> Slots { get; }

#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: слотов не меньше, чем пешек на стороне по настройкам боя</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemBattleSettings>(out var problem);
            if (settings == null)
                throw new InvalidOperationException(problem);
            var max = settings.MaxPawnsPerSide;
            return Slots.Count >= max
                ? new SelfCheckIssue[0]
                : new[]
                {
                    new SelfCheckIssue("slots", SelfCheckIssueKind.Error,
                        $"Слотов {Slots.Count}, а пешек на стороне бывает {max}: лишней негде встать.")
                };
        }
#endif

        protected virtual void OnEnable()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            BattleShowBus.Register(this);
            if (BattleBus.Data.State.HasField())
                Build();
        }

        protected virtual void OnDisable()
        {
            BattleBus.OnStateChanged -= OnStateChanged;
            BattleShowBus.Unregister(this);
            Clear();
            AssetCache.Release(this);
        }

        /// <summary>Вывести на поле пешек стороны, которых касается показ</summary>
        public abstract void BringTargets(AbilityShow show);

        /// <summary>Точка начала атаки слота пешки; пешка не на этой стороне или не на поле — <c>null</c></summary>
        public Transform GetStartPoint(ExamplePawn pawn) => SlotOf(pawn)?.Start;

        /// <summary>Точка атаки слота пешки-цели; пешка не на этой стороне или не на поле — <c>null</c></summary>
        public Transform GetTargetPoint(ExamplePawn pawn) => SlotOf(pawn)?.Target;

        /// <summary>Точка пола — слот пешки; пешка не на этой стороне или не на поле — <c>null</c></summary>
        public Transform GetFloorPoint(ExamplePawn pawn) => SlotOf(pawn)?.Slot;

        /// <summary>
        /// Точка эффектов удара — точка <see cref="HitVfxHandler"/> пешки; хэндлера нет — корень пешки. Пешка не на этой
        /// стороне — <c>null</c>
        /// </summary>
        public Transform GetHitPoint(ExamplePawn pawn)
        {
            if (!_pawns.TryGetValue(pawn, out var go))
                return null;
            var hit = go.GetComponentInChildren<HitVfxHandler>(true);
            return hit != null ? hit.Point : go.transform;
        }

        /// <summary>Слот, в котором стоит пешка; пешка не на этой стороне или не на поле — <c>null</c></summary>
        protected abstract BattleSlot SlotOf(ExamplePawn pawn);

        /// <summary>Поставить на поле стороны нового участника</summary>
        /// <param name="pawn">Участник</param>
        /// <param name="place">Его место в отряде, с 0</param>
        /// <param name="prefab">Префаб пешки</param>
        protected abstract GameObject CreatePawn(ExamplePawn pawn, int place, GameObject prefab);

        /// <summary>Пешки всех участников стороны созданы; сборка окончена, когда завершится этот метод</summary>
        protected abstract UniTask OnBuilt(CancellationToken token);

        /// <summary>Сборка прервана или бой погас: забыть своих пешек. Объекты уничтожит вызывающий</summary>
        protected abstract void OnCleared();

        protected virtual void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next == BattleState.Battle)
                Build();
            else if (next == BattleState.Off)
                Clear();
        }

        /// <summary>
        /// Пешка из префаба под <paramref name="parent"/>; задан <paramref name="slot"/> — сразу стоит в нём
        /// </summary>
        /// <exception cref="InvalidOperationException">На корне префаба нет хранилища</exception>
        protected static GameObject MakePawn(GameObject prefab, Transform parent, ExamplePawn pawn,
            BattleSlot slot = null)
        {
            var go = Instantiate(prefab, parent);
            var data = new PawnShowData(pawn);
            StorageOf(go).SetData(slot != null ? new object[] { data, slot.Master } : new object[] { data });
            return go;
        }

        /// <summary>
        /// Выставить пешку в слот: в общий слой и ссылка на хозяина слота в её хранилище (замена прежней, без
        /// переподцепки остальных данных)
        /// </summary>
        protected void PlaceInSlot(GameObject pawn, BattleSlot slot)
        {
            pawn.transform.SetParent(layer, false);
            StorageOf(pawn).AddData(slot.Master);
        }

        /// <summary>View анимаций пешки</summary>
        /// <exception cref="InvalidOperationException">В префабе его нет</exception>
        protected static T ViewOf<T>(GameObject pawn) where T : Component
        {
            var view = pawn.GetComponentInChildren<T>(true);
            return view != null
                ? view
                : throw new InvalidOperationException($"В префабе пешки «{pawn.name}» нет {typeof(T).Name}.");
        }

        private static DataStorage StorageOf(GameObject pawn) =>
            pawn.TryGetComponent<DataStorage>(out var storage)
                ? storage
                : throw new InvalidOperationException($"На корне префаба пешки «{pawn.name}» нет {nameof(DataStorage)}.");

        private void Build()
        {
            Clear();
            _building = new CancellationTokenSource();
            BuildAsync(_building.Token).Forget();
        }

        /// <summary>Прервать идущую сборку и убрать всех пешек. Префабы остаются за view до его выключения</summary>
        private void Clear()
        {
            if (_building == null)
                return;
            _building.Cancel();
            _building.Dispose();
            _building = null;
            OnCleared();
            foreach (var pawn in _pawns.Values)
                Destroy(pawn);
            _pawns.Clear();
        }

        /// <summary>Собрать пешек стороны; ошибка — бой уходит в «Отказ»: без отчёта о сборке он стоял бы молча</summary>
        private async UniTask BuildAsync(CancellationToken token)
        {
            try
            {
                var side = BattleBus.Data.Index.GetSide(Side);
                for (var place = 0; place < side.Count; place++)
                {
                    var pawn = side[place].Pawn;
                    var id = CharacterParticipant.GetDefinition(pawn).GuidPreset;
                    var prefab = await BattlePawnIndex.Load(this, id, token);
                    _pawns.Add(pawn, CreatePawn(pawn, place, prefab));
                }

                await OnBuilt(token);
                BattleShowBus.ReportBuilt(this);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Штатное прерывание: бой погас, начат заново или view выключился
            }
            catch (Exception exception)
            {
                await BattleUiTools.FaultNextFrame($"пешки стороны {Side} не собраны", exception, token);
            }
        }
    }
}
