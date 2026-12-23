using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.LoaderSystem.Bus;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Controllers;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Presets;
using Vortex.Sdk.OnlineShopSystem.Providers;

namespace Vortex.Sdk.OnlineShopSystem.Bootstrap
{
    /// <summary>
    /// Самозапуск модуля: до первой сцены привязывает контроллеры к шине и встаёт в загрузчик, а на загрузке наполняет
    /// каталог и запускает контроллеры.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ждёт глобальное хранилище — из него читаются права — и базу: по ней проверяется, что предметы товаров
    /// существуют. Площадку загрузка не ждёт: подключение, сверка и цены идут отдельной задачей, а управление сразу
    /// уходит следующей системе.</item>
    /// <item>Своё исключение узел ловит сам: загрузчик из-за него бросил бы все следующие системы. Модуль после него до
    /// перезапуска не работает: ничего не продаёт и новых платежей не принимает.</item>
    /// </list>
    /// </remarks>
    internal sealed class OnlineShopLoader : IProcess
    {
        private const string LogTag = "[OnlineShop]";

        private readonly PurchaseController _purchases;
        private readonly ReceiveController _receiving;
        private readonly ProcessData _processData = new("OnlineShop") { Size = 1 };

        private OnlineShopLoader(PurchaseController purchases, ReceiveController receiving)
        {
            _purchases = purchases;
            _receiving = receiving;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            var purchases = new PurchaseController();
            var receiving = new ReceiveController();
            OnlineShopBus.Bind(purchases, receiving);

            // Без перезагрузки домена в очереди остаётся узел прошлого запуска
            Loader.UnRegister(typeof(OnlineShopLoader));
            Loader.Register(new OnlineShopLoader(purchases, receiving));
        }

        /// <inheritdoc/>
        public ProcessData GetProcessInfo() => _processData;

        /// <inheritdoc/>
        public Type[] WaitingFor() => new[] { typeof(GlobalSaveController), typeof(Database) };

        /// <inheritdoc/>
        public UniTask RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                Launch();
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} Модуль не запущен: {exception}");
            }

            _processData.Progress = 1;
            return UniTask.CompletedTask;
        }

        private void Launch()
        {
            OnlineShopBus.Catalog.Fill(FindGoods());
            if (!OnlineShopBus.IsReady)
            {
                Debug.LogError($"{LogTag} Модуль не запущен: глобальное хранилище не загружено.");
                return;
            }

            _receiving.Start();
            _purchases.Start(FindProvider());
        }

        // Порядок витрины: по имени файла, оно одинаково во всех вариантах издания. Resources порядка не обещает
        private static OnlineGoods[] FindGoods()
        {
            var goods = Resources.LoadAll<OnlineGoods>(string.Empty);
            Array.Sort(goods, (left, right) =>
            {
                var order = string.CompareOrdinal(left.name, right.name);
                return order != 0 ? order : string.CompareOrdinal(left.Guid, right.Guid);
            });
            return goods;
        }

        private static OnlineShopProvider FindProvider()
        {
            var settings = Resources.Load<OnlineShopSettings>(OnlineShopSettings.ResourcePath);
            if (settings == null)
            {
                Debug.LogError($"{LogTag} Нет настроек модуля «Resources/{OnlineShopSettings.ResourcePath}»: покупок за " +
                               "деньги нет.");
                return null;
            }

            var provider = settings.ActiveProvider;
#if UNITY_EDITOR
            if (settings.IsEditionInEditor)
                Debug.LogWarning($"{LogTag} Тестовый провайдер не задан: покупки из редактора идут через площадку издания.");
#endif
            Debug.Log(provider == null
                ? $"{LogTag} Провайдер площадки не задан: покупок за деньги нет."
                : $"{LogTag} Провайдер площадки: {provider.GetType().Name}.");
            return provider;
        }
    }
}
