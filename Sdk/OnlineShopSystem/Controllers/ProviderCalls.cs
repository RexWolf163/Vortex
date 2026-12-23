using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.OnlineShopSystem.Providers;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Вызовы провайдера: у каждого есть предел времени, исключение провайдера — это «ответа нет» и ошибка в лог,
    /// опоздавший ответ отбрасывается.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Провайдер вызывается сразу, внутри вызова операции: в вебе окно оплаты открывается только из нажатия игрока.
    /// Ответ отдаётся не раньше следующего кадра, даже если площадка ответила сразу.</item>
    /// <item>Время — реальное: пауза игры и сворачивание окна его не останавливают.</item>
    /// <item>После остановки (<see cref="Dispose"/>) операции отдают «ответа нет»; что делать дальше, вызывающий решает по
    /// <see cref="IsStopped"/>.</item>
    /// <item>Повторы и смысл ответа — дело вызывающего.</item>
    /// </list>
    /// </remarks>
    internal sealed class ProviderCalls : IDisposable
    {
        private const string LogTag = "[OnlineShop]";

        private readonly OnlineShopProvider _provider;
        private readonly CancellationTokenSource _stop = new();

        /// <param name="provider">Провайдер, который работает в этом запуске</param>
        /// <exception cref="ArgumentNullException">Провайдера нет</exception>
        internal ProviderCalls(OnlineShopProvider provider) =>
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));

        /// <summary>Вызовы остановлены: приложение закрывается или модуль сброшен</summary>
        internal bool IsStopped => _stop.IsCancellationRequested;

        /// <summary>Площадка готова отвечать, вызовы не остановлены</summary>
        internal bool IsReady => !IsStopped && _provider.IsReady;

        /// <summary>
        /// Дождаться готовности площадки. Предела нет; провайдер вернулся неготовым — пауза и новая попытка
        /// </summary>
        /// <returns><c>false</c> — вызовы остановлены или провайдер бросил исключение: он с ошибкой, ждать нечего</returns>
        internal async UniTask<bool> WaitReadyAsync()
        {
            while (!IsReady)
            {
                if (IsStopped)
                    return false;

                try
                {
                    await _provider.WaitReadyAsync(_stop.Token);
                }
                catch (Exception exception)
                {
                    if (!IsStopped)
                        Debug.LogError($"{LogTag} Подключение к площадке прекращено, исключение провайдера: {exception}");
                    return false;
                }

                if (!IsReady)
                    await PauseAsync();
            }

            return true;
        }

        /// <summary>Запустить оплату</summary>
        /// <param name="itemGuid">Guid товара</param>
        /// <returns>Ответ площадки; предел, остановка или исключение — «нет результата»</returns>
        internal UniTask<PaymentResult> PayAsync(string itemGuid) => CallAsync("оплата",
            token => _provider.PayAsync(itemGuid, token), _provider.WaitLimit, PaymentResult.NoResult());

        /// <summary>Запросить список оплаченного</summary>
        internal UniTask<ProviderAnswer<PaidRecord>> GetPaidAsync() => CallAsync("список оплаченного",
            token => _provider.GetPaidAsync(token), _provider.RequestLimit, ProviderAnswer<PaidRecord>.NoAnswer);

        /// <summary>Запросить цены</summary>
        internal UniTask<ProviderAnswer<GoodsPrice>> GetPricesAsync() => CallAsync("цены",
            token => _provider.GetPricesAsync(token), _provider.RequestLimit, ProviderAnswer<GoodsPrice>.NoAnswer);

        /// <summary>Подтвердить платёж. Дошло ли подтверждение, неизвестно: сбой провайдер пишет в лог сам</summary>
        /// <param name="paymentId">Id платежа</param>
        /// <param name="kind">Вид товара</param>
        internal async UniTask ConfirmAsync(string paymentId, GoodsKind kind) => await CallAsync("подтверждение",
            async token =>
            {
                await _provider.ConfirmDeliveryAsync(paymentId, kind, token);
                return true;
            }, _provider.RequestLimit, false);

        /// <summary>Пауза провайдера между повторами; остановка её прерывает</summary>
        internal UniTask PauseAsync() => WaitAsync(() => IsStopped, _provider.RetryPause);

        /// <summary>Остановить все вызовы и ожидания; повторный вызов безвреден</summary>
        public void Dispose() => Cancel(_stop);

        private async UniTask<T> CallAsync<T>(string operation, Func<CancellationToken, UniTask<T>> call, float limit,
            T noAnswer)
        {
            var answer = new Answer<T>(noAnswer);
            var cancel = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
            RunAsync(operation, call, cancel, answer).Forget();

            await WaitAsync(() => answer.IsDone || IsStopped, limit);
            if (!answer.IsDone)
            {
                if (!IsStopped)
                    Debug.LogWarning($"{LogTag} Площадка, {operation}: ответа нет за {limit} с.");
                Cancel(cancel);
                // Провайдер по сигналу остановки мог закончить с тем, что уже знает, например с id платежа
                await UniTask.NextFrame();
            }

            answer.IsClosed = true;
            return answer.Value;
        }

        private static async UniTaskVoid RunAsync<T>(string operation, Func<CancellationToken, UniTask<T>> call,
            CancellationTokenSource cancel, Answer<T> answer)
        {
            try
            {
                var value = await call(cancel.Token);
                if (answer.IsClosed)
                    Debug.LogWarning($"{LogTag} Площадка, {operation}: ответ опоздал и отброшен.");
                else
                    answer.Value = value;
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                // Остановленный вызов: «ответа нет» уже стоит в ответе
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} Площадка, {operation}: исключение провайдера: {exception}");
            }
            finally
            {
                answer.IsDone = true;
                cancel.Dispose();
            }
        }

        // Хотя бы один кадр проходит всегда
        private static async UniTask WaitAsync(Func<bool> isDone, float seconds)
        {
            var end = Time.realtimeSinceStartupAsDouble + seconds;
            do
                await UniTask.NextFrame();
            while (!isDone() && Time.realtimeSinceStartupAsDouble < end);
        }

        private static void Cancel(CancellationTokenSource source)
        {
            try
            {
                source.Cancel();
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} Исключение провайдера в ответ на остановку: {exception}");
            }
        }

        private sealed class Answer<T>
        {
            internal Answer(T noAnswer) => Value = noAnswer;

            internal T Value { get; set; }
            internal bool IsDone { get; set; }
            internal bool IsClosed { get; set; }
        }
    }
}
