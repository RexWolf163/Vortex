using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Сторона противника на поле: каждая пешка весь бой стоит в слоте своего места в отряде.
    /// <list type="bullet">
    /// <item>Появление (<see cref="EnemyPawnView.Appear"/>) встаёт в очередь пешки сразу при её создании, удерживаемым, и
    /// отпускается у всех вместе после паузы <see cref="startDelay"/>.</item>
    /// <item>Слоты мест, на которых никого нет, выключены. Павший места не освобождает.</item>
    /// </list>
    /// </summary>
    public class BattleFieldEnemiesView : BattleFieldSideView
    {
        /// <summary>
        /// Слоты мест стороны противника: место в отряде — индекс в списке (не порядок в иерархии). Слотов не меньше, чем
        /// пешек на стороне по настройкам боя
        /// </summary>
        [SerializeField] private BattleSlot[] slots = new BattleSlot[0];

        /// <summary>
        /// Пауза после сборки до появления пешек, секунды
        /// </summary>
        [SerializeField, Min(0)] private float startDelay;

        private readonly Dictionary<ExamplePawn, BattleSlot> _places = new();

        private readonly List<EnemyPawnView> _views = new();

        protected override int Side => BattleSides.Enemy;

        protected override IReadOnlyList<BattleSlot> Slots => slots;

        /// <summary>Пешки противника всегда на поле — выводить некого</summary>
        public override void BringTargets(AbilityShow show)
        {
        }

        protected override BattleSlot SlotOf(ExamplePawn pawn) => _places.GetValueOrDefault(pawn);

        protected override GameObject CreatePawn(ExamplePawn pawn, int place, GameObject prefab)
        {
            var slot = slots[place];
            slot.Slot.gameObject.SetActive(true);
            _places.Add(pawn, slot);
            var go = MakePawn(prefab, layer, pawn, slot);
            var view = ViewOf<EnemyPawnView>(go);
            _views.Add(view);
            view.Appear(hold: true).Forget(Debug.LogException);
            return go;
        }

        protected override async UniTask OnBuilt(CancellationToken token)
        {
            for (var i = BattleBus.Data.Index.GetSide(Side).Count; i < slots.Length; i++)
                slots[i].Slot.gameObject.SetActive(false);
            await UniTask.Delay(TimeSpan.FromSeconds(startDelay), cancellationToken: token);
            foreach (var view in _views)
                view.ReleaseAppear();
        }

        protected override void OnCleared()
        {
            _places.Clear();
            _views.Clear();
        }
    }
}
