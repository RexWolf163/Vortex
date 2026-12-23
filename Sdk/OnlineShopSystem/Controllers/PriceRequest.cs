using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Providers;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Получение цен: запрос с повторами, пока цены не придут. Приходят один раз за запуск; «ответа нет» полученных цен
    /// не стирает.
    /// </summary>
    internal sealed class PriceRequest
    {
        private const string LogTag = "[OnlineShop]";

        private readonly OnlineShopProvider _provider;
        private readonly ProviderCalls _calls;
        private bool _hasPrices;
        private bool _isRunning;

        /// <param name="provider">Провайдер: число повторов</param>
        /// <param name="calls">Вызовы этого провайдера</param>
        internal PriceRequest(OnlineShopProvider provider, ProviderCalls calls)
        {
            _provider = provider;
            _calls = calls;
        }

        /// <summary>Запросить цены. Цены уже есть или запрос идёт — ничего не делает</summary>
        internal async UniTask RunAsync()
        {
            if (_hasPrices || _isRunning)
                return;

            _isRunning = true;
            try
            {
                for (var retry = 0; !_calls.IsStopped; retry++)
                {
                    var answer = await _calls.GetPricesAsync();
                    if (_calls.IsStopped)
                        return;

                    if (answer.HasAnswer)
                    {
                        OnlineShopBus.Prices.Replace(answer.Items);
                        _hasPrices = true;
                        OnlineShopBus.MarkPricesChanged();
                        return;
                    }

                    if (retry >= _provider.RetryCount)
                    {
                        Debug.LogWarning($"{LogTag} Цены не получены, товары не продаются до следующей сверки.");
                        return;
                    }

                    await _calls.PauseAsync();
                }
            }
            finally
            {
                _isRunning = false;
            }
        }
    }
}
