using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battlefields.Controllers;
using Vortex.BattleSystem.Examples.Battlefields.Model;
using Vortex.Core.AssetHandleSystem;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Фон поля боя, неизменный на время боя. Пешек ставят стороны поля — <see cref="BattleFieldPlayerView"/> и
    /// <see cref="BattleFieldEnemiesView"/>.
    /// <list type="bullet">
    /// <item>Фон — по ключу поля идущего боя: ставится, когда бой начался или view включился посреди него; убирается,
    /// когда бой погас или view выключился. Ключ пуст — бой без фона.</item>
    /// <item>Префаб фона удерживается, пока фон стоит. Следующая сборка начинается, когда прежняя отпустила свой
    /// префаб: у одного поля он общий.</item>
    /// </list>
    /// </summary>
    public class BattleFieldView : MonoBehaviour
    {
        [SerializeField] private Transform battlefieldContainer;

        [SerializeField, StateSwitcher(typeof(SwitcherState))]
        private UIStateSwitcher loadingStateSwitcher;

        /// <summary>Отмена текущей сборки; фона нет — <c>null</c></summary>
        private CancellationTokenSource _building;

        /// <summary>Последняя сборка: завершается, когда её префаб отпущен; исключений не отдаёт</summary>
        private UniTask _lastBuild = UniTask.CompletedTask;

        private void OnEnable()
        {
            BattleBus.OnStateChanged += OnStateChanged;
            loadingStateSwitcher.Set(SwitcherState.Off);
            if (BattleBus.Data.State.HasField())
                Build();
        }

        private void OnDisable()
        {
            BattleBus.OnStateChanged -= OnStateChanged;
            Clear();
        }

        private void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next == BattleState.Battle)
                Build();
            else if (next == BattleState.Off)
                Clear();
        }

        private void Build()
        {
            Clear();
            var key = BattleBus.Data.GetExtension<BattlefieldData>().Key;
            if (string.IsNullOrEmpty(key))
                return;
            _building = new CancellationTokenSource();
            _lastBuild = BuildAsync(_lastBuild, BattlefieldController.GetPrefab(key), _building.Token);
        }

        /// <summary>Прервать идущую сборку и убрать фон</summary>
        private void Clear()
        {
            if (_building == null)
                return;
            _building.Cancel();
            _building.Dispose();
            _building = null;
            loadingStateSwitcher.Set(SwitcherState.Off);
            for (var i = battlefieldContainer.childCount - 1; i >= 0; i--)
                Destroy(battlefieldContainer.GetChild(i).gameObject);
        }

        /// <summary>Поставить фон и держать его префаб до отмены; ошибка — в лог</summary>
        private async UniTask BuildAsync(UniTask previous, AssetHandle<GameObject> prefab, CancellationToken token)
        {
            await previous;
            try
            {
                await BattlePawnIndex.WaitAssetCacheReady(token);
                // Отпустить префаб можно только после конца загрузки, поэтому отмена её не прерывает
                var asset = await prefab.LoadAsync();
                if (!token.IsCancellationRequested)
                {
                    Instantiate(asset, battlefieldContainer);
                    loadingStateSwitcher.Set(SwitcherState.On);
                    await UniTask.WaitUntilCanceled(token);
                }

                prefab.Release();
            }
            catch (OperationCanceledException)
            {
                // Бой погас раньше, чем началась загрузка
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }
    }
}
