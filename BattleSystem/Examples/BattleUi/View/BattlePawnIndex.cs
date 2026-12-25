using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Unity.AssetCacheSystem.Bus;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Индекс префабов пешек: id записи персонажа → AssetReference. Строится один раз за запуск, на готовности Database, из
    /// списков <see cref="PrefabBinder"/> в настройках (<see cref="BattleSystemBattleUiSettings.PawnBinders"/>).
    /// Сами префабы здесь НЕ хранятся — их держит <c>AssetCache</c> за владельцем, запросившим <see cref="Load"/>
    /// </summary>
    internal static class BattlePawnIndex
    {
        private static readonly Dictionary<string, AssetReference> Links = new();

        /// <summary>
        /// Готовность индекса. Источник завершения, а не задача: его можно ждать сколько угодно раз, в том числе
        /// до построения
        /// </summary>
        private static UniTaskCompletionSource _ready = new();

        /// <summary>
        /// Дождаться индекса. Не построился — исключение, с которым упало построение
        /// </summary>
        internal static UniTask WaitReady(CancellationToken token) => _ready.Task.AttachExternalCancellation(token);

        /// <summary>
        /// Есть ли у персонажа префаб пешки. Спрашивать после <see cref="WaitReady"/>
        /// </summary>
        /// <param name="id">Id записи персонажа</param>
        internal static bool HasPrefab(string id) =>
            Links.TryGetValue(id, out var reference) && reference.RuntimeKeyIsValid();

        /// <summary>
        /// Префаб пешки бойца через <c>AssetCache</c> с регистрацией владения за <paramref name="owner"/>.
        /// Ждёт готовности индекса и кэша. Fail-fast: неизвестный id — <see cref="KeyNotFoundException"/>, строка без
        /// префаба — <see cref="InvalidOperationException"/>
        /// </summary>
        internal static async UniTask<GameObject> Load(object owner, string id, CancellationToken token)
        {
            await WaitReady(token);
            await WaitAssetCacheReady(token);

            if (!Links.TryGetValue(id, out var reference))
                throw new KeyNotFoundException($"[BattlePawnIndex] Prefab id '{id}' не найден в индексе.");
            if (!reference.RuntimeKeyIsValid())
                throw new InvalidOperationException($"[BattlePawnIndex] Пешке '{id}' не назначен префаб.");

            return await AssetCache.Load<GameObject>(owner, reference, token);
        }

        /// <summary>
        /// Ожидание готовности <see cref="AssetCache"/> по его <see cref="AssetCache.OnReady"/>; уже готов — сразу
        /// </summary>
        internal static async UniTask WaitAssetCacheReady(CancellationToken token)
        {
            if (AssetCache.IsReady)
                return;

            var ready = new UniTaskCompletionSource();

            void OnReady() => ready.TrySetResult();

            AssetCache.OnReady.Subscribe(OnReady);
            try
            {
                using (token.Register(() => ready.TrySetCanceled(token)))
                    await ready.Task;
            }
            finally
            {
                AssetCache.OnReady.Unsubscribe(OnReady);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            Links.Clear();
            _ready = new UniTaskCompletionSource();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart() => Database.OnInit += Build;

        /// <summary>
        /// Построение с отметкой готовности: ошибка логируется и передаётся ожидающим
        /// </summary>
        private static void Build()
        {
            try
            {
                ReadLinks(BattleSystemBattleUiSettings.Load().PawnBinders);
                _ready.TrySetResult();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _ready.TrySetException(e);
            }
        }

        /// <summary>
        /// Пишет строки списков (id, AssetReference) в индекс
        /// </summary>
        /// <exception cref="InvalidOperationException">Списков нет</exception>
        private static void ReadLinks(PrefabBinder[] binders)
        {
            if (binders.Length == 0)
                throw new InvalidOperationException("[BattlePawnIndex] Списки префабов пешек в настройках боя не заданы.");

            foreach (var binder in binders)
            foreach (var bind in binder.List)
                Links.AddNew(bind.Id, bind.Prefab);
        }
    }
}
