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
    /// <see cref="PrefabBinder"/>-ассетов по label из настроек (<see cref="BattleSystemBattleUiSettings.PawnPrefabLabel"/>).
    /// Сами префабы здесь НЕ хранятся — их держит <c>AssetCache</c> за владельцем, запросившим <see cref="Load"/>
    /// </summary>
    internal static class BattlePawnIndex
    {
        private static readonly Dictionary<string, AssetReference> Links = new();

        /// <summary>
        /// Готовность индекса. Источник завершения, а не задача: его можно ждать сколько угодно раз, в том числе
        /// пока индекс ещё строится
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

        private static void Build() =>
            BuildAsync(BattleSystemBattleUiSettings.Load().PawnPrefabLabel, _ready).Forget(Debug.LogException);

        /// <summary>
        /// Построение с отметкой готовности: ошибка логируется и передаётся ожидающим.
        /// НЕ привязано к токену представления: операция короткая, наполняет статический индекс
        /// </summary>
        private static async UniTask BuildAsync(string label, UniTaskCompletionSource ready)
        {
            try
            {
                await LoadLinksAsync(label);
                ready.TrySetResult();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ready.TrySetException(e);
            }
        }

        /// <summary>
        /// Грузит все <see cref="PrefabBinder"/> по label и пишет их (id, AssetReference) в индекс. Handle на биндеры
        /// освобождается сразу — AssetReference внутри валидны без удержания биндеров
        /// </summary>
        /// <exception cref="InvalidOperationException">Label не задан</exception>
        private static async UniTask LoadLinksAsync(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                throw new InvalidOperationException("[BattlePawnIndex] Label префабов пешек в настройках боя не задан.");

            var handle = Addressables.LoadAssetsAsync<PrefabBinder>(label,
                p =>
                {
                    foreach (var bind in p.List) Links.AddNew(bind.Id, bind.Prefab);
                });
            await handle.ToUniTask();
            if (handle.IsValid()) Addressables.Release(handle);
        }
    }
}
