using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.EffectSpawnSystem.Bus;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.Misc;
using Random = UnityEngine.Random;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits
{
    /// <summary>
    /// VFX удара по пешке: каждое попадание по пешке из хранилища (<see cref="BattleShowBus.OnHit"/>) добавляет эффект
    /// своего исхода в очередь. Тип эффекта — префаб по исходу (<see cref="bindings"/>): урон, лечение и прочее
    /// различаются только выбором эффекта. Исхода нет в привязках — эффекта нет.
    /// <list type="bullet">
    /// <item>Эффекты выходят по одному, в порядке попаданий: первый — сразу, каждый следующий — через случайную паузу
    /// после предыдущего (<see cref="delay"/>). Паузу игры отсчёт не учитывает.</item>
    /// <item>Место — точка <see cref="point"/> плюс случайный сдвиг (<see cref="offsetX"/>, <see cref="offsetY"/>).</item>
    /// <item>В эффект уходит число — величина изменения здоровья без знака (<see cref="IntData"/>, закрыт ключом
    /// хэндлера).</item>
    /// <item>Пешка выключена или сменила бойца — ждущие эффекты снимаются.</item>
    /// </list>
    /// </summary>
    public class HitVfxHandler : DataStorageView<PawnShowData>
    {
        /// <summary>
        /// Привязка «исход удара → префаб эффекта»
        /// </summary>
        [Serializable]
        private struct Binding
        {
            [HorizontalGroup, HideLabel] public HitOutcome outcome;

            [HorizontalGroup, HideLabel, Tooltip("Префаб эффекта: EffectView + TweenerHub, DataStorage для числа.")]
            public GameObject effect;
        }

        [SerializeField, Tooltip("Точка появления эффекта. Пусто — сам объект хэндлера.")]
        private Transform point;

        [SerializeField, Tooltip("Исход удара → префаб эффекта. Исхода нет в списке — эффекта нет; повтор — берётся первый.")]
        private Binding[] bindings = new Binding[0];

        [SerializeField, MinMaxSlider(0, 2, true),
         Tooltip("Пауза между эффектами, секунды: случайная в этих границах.")]
        private Vector2 delay = new(0.1f, 0.3f);

        [SerializeField, MinMaxSlider(-300, 300, true),
         Tooltip("Сдвиг эффекта от точки по горизонтали: случайный в этих границах, в единицах точки.")]
        private Vector2 offsetX = new(-40f, 40f);

        [SerializeField, MinMaxSlider(-300, 300, true),
         Tooltip("Сдвиг эффекта от точки по вертикали: случайный в этих границах, в единицах точки.")]
        private Vector2 offsetY = new(-20f, 20f);

        /// <summary>
        /// Ключ-владелец реактивов-чисел, уходящих в эффекты
        /// </summary>
        private readonly object _key = new();

        /// <summary>
        /// Эффекты, ждущие своей очереди: префаб и число
        /// </summary>
        private readonly Queue<(GameObject Effect, int Value)> _queue = new();

        /// <summary>
        /// Идёт пауза после последнего эффекта: новый ждёт её конца
        /// </summary>
        private bool _isPaused;

        /// <summary>
        /// Точка эффектов удара по пешке: <see cref="point"/>, пусто — сам объект хэндлера. В неё же целятся эффекты
        /// атакующего (<see cref="AttackVfxHandler"/>)
        /// </summary>
        public Transform Point => point != null ? point : transform;

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                BattleShowBus.OnHit += OnHit;
        }

        protected override void DeInit()
        {
            BattleShowBus.OnHit -= OnHit;
            TimeController.RemoveCall(this);
            _queue.Clear();
            _isPaused = false;
            base.DeInit();
        }

        protected override void OnDataUpdated()
        {
        }

        private void OnHit(ExamplePawn pawn, PawnHit hit)
        {
            if (pawn != Data.Pawn)
                return;
            var effect = FindEffect(hit.Outcome);
            if (effect == null)
                return;
            _queue.Enqueue((effect, hit.Value));
            if (!_isPaused)
                SpawnNext();
        }

        /// <summary>
        /// Выпустить следующий эффект и начать паузу; очередь пуста — пауза кончилась, следующее попадание выйдет сразу
        /// </summary>
        private void SpawnNext()
        {
            _isPaused = _queue.Count > 0;
            if (!_isPaused)
                return;

            TimeController.Call(SpawnNext, Random.Range(delay.x, delay.y), this);
            var (effect, number) = _queue.Dequeue();
            var value = new IntData(number);
            value.SetOwner(_key);
            var offset = new Vector3(Random.Range(offsetX.x, offsetX.y), Random.Range(offsetY.x, offsetY.y));
            EffectSpawn.SpawnWithData(Point, effect, value, Point.TransformPoint(offset));
        }

        /// <summary>
        /// Префаб эффекта исхода; нет привязки — <c>null</c>
        /// </summary>
        private GameObject FindEffect(HitOutcome outcome)
        {
            foreach (var binding in bindings)
                if (binding.outcome == outcome)
                    return binding.effect;
            return null;
        }
    }
}
