using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Единственный писатель прав <see cref="GoodsRightsData"/>: приём платежа, отзыв платежей товара, прибавка к
    /// счётчику. Здесь же поиск товара по id платежа.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Операции меняют только память. Модуль фиксирует вызывающий — один раз после своего шага.</item>
    /// <item>Глобальное хранилище должно быть загружено: загрузка стёрла бы изменения, поэтому до неё — исключение.</item>
    /// <item>Ошибка вызывающего — исключение до первого изменения. Негодные данные площадки — ответ операции и ошибка в
    /// лог.</item>
    /// <item>Не вызывать из обработчиков <see cref="GlobalSaveController.OnChanged"/> и
    /// <see cref="GlobalSaveController.OnWritten"/>: изменение, которое ещё не записано, сойдёт за записанное. Код после
    /// <c>await</c>, который завершает такой обработчик, выполняется внутри него: до изменения прав дождаться следующего
    /// кадра.</item>
    /// </list>
    /// </remarks>
    internal static class GoodsRightsController
    {
        private const string LogTag = "[OnlineShop]";

        /// <summary>
        /// Принять платёж: добавить его id к праву на товар. Один id принимается один раз на весь модуль
        /// </summary>
        /// <param name="data">Права</param>
        /// <param name="itemGuid">Guid товара каталога; есть ли такой товар, проверяет вызывающий</param>
        /// <param name="paymentId">Id платежа из списка оплаченного; хранится как есть, пробелы по краям не обрезаются</param>
        /// <exception cref="ArgumentException">Guid товара или id платежа пуст</exception>
        /// <exception cref="InvalidOperationException">Глобальное хранилище не загружено</exception>
        internal static PaymentAcceptance AcceptPayment(this GoodsRightsData data, string itemGuid, string paymentId)
        {
            RequireStorage(nameof(AcceptPayment));
            RequireText(itemGuid, nameof(itemGuid));
            RequireText(paymentId, nameof(paymentId));

            if (!IsStorable(paymentId))
            {
                Debug.LogError($"{LogTag} Платёж «{Escape(paymentId)}» за товар «{itemGuid}» не принят: " +
                               "в id есть недопустимый символ.");
                return PaymentAcceptance.Rejected;
            }

            var owner = FindOwner(data, paymentId);
            if (owner == itemGuid)
                return PaymentAcceptance.AlreadyAccepted;

            if (owner != null)
            {
                Debug.LogError($"{LogTag} Платёж «{paymentId}» пришёл за товар «{itemGuid}», а принят за «{owner}». " +
                               "Права не изменены.");
                return PaymentAcceptance.AcceptedForOtherItem;
            }

            if (!data.Payments.TryGetValue(itemGuid, out var payments))
                data.Payments[itemGuid] = payments = new List<string>();

            payments.Add(paymentId);
            Debug.Log($"{LogTag} Платёж «{paymentId}» добавлен к праву на товар «{itemGuid}», ждёт записи.");
            return PaymentAcceptance.Accepted;
        }

        /// <summary>
        /// Отозвать все платежи товара. Счётчик применений остаётся: купленное снова не даст применить уже применённое
        /// </summary>
        /// <param name="data">Права</param>
        /// <param name="itemGuid">Guid постоянного товара. Вид писатель не знает: расходники не отзываются, и следит за
        /// этим вызывающий</param>
        /// <returns>Сколько платежей снято; 0 — снимать было нечего</returns>
        /// <exception cref="ArgumentException">Guid пуст</exception>
        /// <exception cref="InvalidOperationException">Глобальное хранилище не загружено</exception>
        internal static int RevokePayments(this GoodsRightsData data, string itemGuid)
        {
            RequireStorage(nameof(RevokePayments));
            RequireText(itemGuid, nameof(itemGuid));

            if (!data.Payments.TryGetValue(itemGuid, out var payments) || payments.Count == 0)
                return 0;

            var count = payments.Count;
            var ids = string.Join("», «", payments);
            payments.Clear();
            Debug.Log($"{LogTag} Право на товар «{itemGuid}» отозвано, ждёт записи. Снятые платежи: «{ids}».");
            return count;
        }

        /// <summary>
        /// Прибавить к счётчикам применения, которые записал сейв (<see cref="UnsavedUsesController.TakeSaved"/>)
        /// </summary>
        /// <param name="data">Права</param>
        /// <param name="uses">Guid товара → сколько применений прибавить, не меньше 1; пустой набор ничего не меняет</param>
        /// <exception cref="ArgumentNullException">Набора нет</exception>
        /// <exception cref="ArgumentException">Guid пуст или число меньше 1; счётчики не изменены</exception>
        /// <exception cref="InvalidOperationException">Глобальное хранилище не загружено</exception>
        internal static void AddUses(this GoodsRightsData data, IReadOnlyDictionary<string, int> uses)
        {
            RequireStorage(nameof(AddUses));
            if (uses == null)
                throw new ArgumentNullException(nameof(uses));

            foreach (var pair in uses)
            {
                RequireText(pair.Key, nameof(uses));
                if (pair.Value < 1)
                    throw new ArgumentException($"Товар «{pair.Key}»: число применений {pair.Value} меньше 1.",
                        nameof(uses));
            }

            foreach (var pair in uses)
            {
                data.UsedCounts.TryGetValue(pair.Key, out var count);
                data.UsedCounts[pair.Key] = count + pair.Value;
            }
        }

        /// <summary>За каким товаром числится платёж</summary>
        /// <param name="data">Права</param>
        /// <param name="paymentId">Id платежа</param>
        /// <returns>Guid товара; <c>null</c> — платёж не принят</returns>
        /// <exception cref="ArgumentException">Id пуст</exception>
        /// <exception cref="InvalidOperationException">Глобальное хранилище не загружено</exception>
        internal static string FindItemGuid(this GoodsRightsData data, string paymentId)
        {
            RequireStorage(nameof(FindItemGuid));
            RequireText(paymentId, nameof(paymentId));
            return FindOwner(data, paymentId);
        }

        private static string FindOwner(GoodsRightsData data, string paymentId)
        {
            foreach (var pair in data.Payments)
                if (pair.Value.Contains(paymentId))
                    return pair.Key;

            return null;
        }

        // Недопустимый в XML символ откатил бы запись модуля. Управляющие запрещены отдельно: «\r» запись проходит, но
        // читается как «\n» — id перестал бы совпадать, и платёж засчитался бы второй раз
        private static bool IsStorable(string paymentId)
        {
            foreach (var symbol in paymentId)
                if (char.IsControl(symbol))
                    return false;

            try
            {
                XmlConvert.VerifyXmlChars(paymentId);
                return true;
            }
            catch (XmlException)
            {
                return false;
            }
        }

        // Для лога: всё, кроме печатных символов ASCII, — кодом; обратная черта тоже, иначе запись неоднозначна
        private static string Escape(string text)
        {
            var result = new StringBuilder(text.Length);
            foreach (var symbol in text)
                if (symbol < ' ' || symbol > '~' || symbol == '\\')
                    result.Append("\\u").Append(((int)symbol).ToString("X4"));
                else
                    result.Append(symbol);

            return result.ToString();
        }

        private static void RequireStorage(string operation)
        {
            if (!GlobalSaveController.IsInit)
                throw new InvalidOperationException($"{operation}: глобальное хранилище не загружено.");
        }

        private static void RequireText(string value, string name)
        {
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("Пустое значение.", name);
        }
    }
}
