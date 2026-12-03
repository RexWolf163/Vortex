using System.Collections.Generic;
using Spine;
using UnityEngine;
using Vortex.SpineExtensions.Links.AnimationChains.Controllers;
using Vortex.SpineExtensions.Links.AnimationChains.Model;
using AnimationState = Spine.AnimationState;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.SpineExtensions.Links.AnimationChains.Handlers
{
    /// <summary>
    /// Пускатель цепочек: при каждом включении компонента запускает свои цепочки <see cref="AnimationChain"/>
    /// (<c>Play</c> — вход по текущей анимации канала, затем целевая) в порядке списка.
    /// Ошибки конфигурации цепочки пишутся в лог контроллером, канал при этом не трогается.
    /// При выключении переход не прерывается: это забота держателя скелета
    ///
    /// С флагом <c>disableOnComplete</c> выключает свой GameObject, когда все запущенные цепочки разрешились:
    /// целевая доиграла (первое событие <c>Complete</c> её записи; у цикловой — конец первого цикла) либо сорвалась
    /// (запись ушла в <c>Dispose</c>, не доиграв: убрана из очереди, прервана и снята). Таймеров нет — только
    /// события записей Spine. Сорванная цепочка не ожидается
    /// </summary>
    /// <remarks>
    /// Цепочка, чей запуск не состоялся (ошибка конфигурации, канал не тронут), в ожидание не попадает.
    /// Внутри <c>OnEnable</c> объект не выключается (Unity не даёт менять активность во время активации): если к концу
    /// запуска ждать нечего — ни одна цепочка не запустилась или все сорвались уже при запуске следующих, — объект
    /// остаётся включённым
    /// </remarks>
    public sealed class AnimationChainOnEnableHandler : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, Tooltip("Цепочки, запускаемые при включении компонента, в порядке списка.")]
        private AnimationChain[] chains = new AnimationChain[0];

        [SerializeField,
         Tooltip("Выключить GameObject хэндлера, когда целевые всех запущенных цепочек доиграют (первый Complete). " +
                 "Сорванная цепочка не ожидается.")]
        private bool disableOnComplete;

        /// <summary>
        /// Записи целевых, чьего завершения ждём. Каждая подписана на <c>Complete</c> и <c>Dispose</c>; запись
        /// покидает список не позже своего <c>Dispose</c>, поэтому возвращённых в пул Spine записей здесь нет
        /// </summary>
        private readonly List<TrackEntry> _awaited = new();

        private AnimationState.TrackEntryDelegate _onResolved;

        /// <summary>Идёт запуск из <c>OnEnable</c>: выключать объект нельзя</summary>
        private bool _launching;

        private void Awake() => _onResolved = OnTargetResolved;

        private void OnEnable()
        {
            _launching = true;
            for (var i = 0; i < chains.Length; i++)
                Launch(chains[i]);
            _launching = false;
        }

        private void OnDisable() => ReleaseAll();

        /// <summary>Запуск цепочки; с флагом — постановка её целевой записи в ожидание</summary>
        private void Launch(AnimationChain chain)
        {
            if (!disableOnComplete)
            {
                chain.Play();
                return;
            }

            var state = chain.Skeleton != null ? SpineCompat.GetAnimationState(chain.Skeleton) : null;
            var before = state != null ? SpineCompat.GetTrack(state, chain.Channel) : null;

            chain.Play();

            if (state == null)
                return;

            var target = FindLaunchedTarget(state, chain, before);
            if (target == null)
                return;

            target.Complete += _onResolved;
            target.Dispose += _onResolved;
            _awaited.Add(target);
        }

        /// <summary>
        /// Запись целевой, поставленная запуском: в очереди за входом либо сразу на канале. Запись канала та же, что до
        /// запуска, — запуск не состоялся
        /// </summary>
        private static TrackEntry FindLaunchedTarget(AnimationState state, AnimationChain chain, TrackEntry before)
        {
            var current = SpineCompat.GetTrack(state, chain.Channel);
            if (current == null || current == before)
                return null;

            var next = current.Next;
            if (next != null && next.Animation.Name == chain.Target)
                return next;

            return current.Animation.Name == chain.Target ? current : null;
        }

        /// <summary>
        /// Целевая доиграла (<c>Complete</c>) или ушла, не доиграв (<c>Dispose</c>): ожидание снимается; ждать больше
        /// нечего — объект выключается
        /// </summary>
        private void OnTargetResolved(TrackEntry entry)
        {
            if (!_awaited.Remove(entry))
                return;

            Unsubscribe(entry);

            if (_awaited.Count == 0 && !_launching)
                gameObject.SetActive(false);
        }

        private void ReleaseAll()
        {
            for (var i = 0; i < _awaited.Count; i++)
                Unsubscribe(_awaited[i]);
            _awaited.Clear();
        }

        private void Unsubscribe(TrackEntry entry)
        {
            entry.Complete -= _onResolved;
            entry.Dispose -= _onResolved;
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            for (var i = 0; i < chains.Length; i++)
                issues.AddNested($"{nameof(chains)}[{i}]", chains[i]);
            return issues;
        }
#endif
    }
}
