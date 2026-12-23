using System;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Единственный писатель хода оплаты <see cref="PaymentWaiting"/>: этап, номер повтора, итог.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ход оплаты назад не идёт, а после итога экземпляр не меняется: нарушение — исключение.</item>
    /// <item>Об изменениях писатель не сообщает: событие поднимает вызывающий.</item>
    /// </list>
    /// </remarks>
    internal static class PaymentWaitingController
    {
        /// <summary>Записать, чего теперь ждёт оплата</summary>
        /// <param name="waiting">Ожидание</param>
        /// <param name="stage">Нынешний этап или следующий за ним</param>
        /// <exception cref="InvalidOperationException">Итог уже записан</exception>
        /// <exception cref="ArgumentException">Этап раньше нынешнего или вне перечисления</exception>
        internal static void SetStage(this PaymentWaiting waiting, PaymentWaitingStage stage)
        {
            RequireNoResult(waiting);
            if (stage < waiting.Stage || !Enum.IsDefined(typeof(PaymentWaitingStage), stage))
                throw new ArgumentException($"Ожидание оплаты: этап «{stage}» после «{waiting.Stage}».", nameof(stage));

            waiting.Stage = stage;
        }

        /// <summary>Записать номер начатого повторного запроса списка оплаченного</summary>
        /// <param name="waiting">Ожидание</param>
        /// <param name="number">Номер повтора, не меньше нынешнего</param>
        /// <exception cref="InvalidOperationException">Итог уже записан</exception>
        /// <exception cref="ArgumentException">Номер меньше нынешнего</exception>
        internal static void SetRetryNumber(this PaymentWaiting waiting, int number)
        {
            RequireNoResult(waiting);
            if (number < waiting.RetryNumber)
                throw new ArgumentException($"Ожидание оплаты: повтор {number} после {waiting.RetryNumber}.",
                    nameof(number));

            waiting.RetryNumber = number;
        }

        /// <summary>Записать итог. Можно на любом этапе, но только один раз</summary>
        /// <param name="waiting">Ожидание</param>
        /// <param name="result">Итог покупки</param>
        /// <exception cref="InvalidOperationException">Итог уже записан</exception>
        /// <exception cref="ArgumentNullException">Итога нет</exception>
        internal static void SetResult(this PaymentWaiting waiting, PurchaseResult result)
        {
            RequireNoResult(waiting);
            waiting.Result = result ?? throw new ArgumentNullException(nameof(result));
        }

        private static void RequireNoResult(PaymentWaiting waiting)
        {
            if (waiting.Result != null)
                throw new InvalidOperationException($"Оплата товара «{waiting.ItemGuid}» уже закончена.");
        }
    }
}
