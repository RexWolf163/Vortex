using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Наблюдатель в ростере боя: слот поставщиков его носителей (регистрация один раз за сессию на поставщика, без
    /// снятия), создание служебной пешки шагом процесса загрузки и постановка корня от неё — с целями вызывающего или
    /// без адресата (цель — сам Наблюдатель). Решений о ходе и о выборе целей здесь нет — их принимают системы.
    /// </summary>
    /// <remarks>
    /// Носители Наблюдателя берутся у поставщиков, зарегистрированных к моменту его создания, в порядке регистрации.
    /// Что набор не меняется во время боя, держит контракт потребителей: логики не вызывают над Наблюдателем команд
    /// основы. Слот освобождается только стартом следующей сессии.
    /// </remarks>
    internal static class BattleObserverController
    {
        private static readonly List<IObserverCarrierProvider> Providers = new();

        /// <summary>Регистрация поставщика носителя</summary>
        /// <param name="provider">Поставщик</param>
        /// <returns>Зарегистрирован; нет — пустой или уже зарегистрированный поставщик (ошибка в лог)</returns>
        internal static bool RegisterProvider(IObserverCarrierProvider provider)
        {
            if (provider == null)
                return Refuse("Регистрация пустого поставщика носителя Наблюдателя.");
            if (Providers.Contains(provider))
                return Refuse("Поставщик носителя Наблюдателя уже зарегистрирован в этой сессии.");
            Providers.Add(provider);
            return true;
        }

        /// <summary>
        /// Первый шаг процесса загрузки: пешка Наблюдателя — в модель и в ростер, носители от поставщиков сразу
        /// «действуют», подготовка основы. Вызывается шагом боя при свободном ImpactWave, вне оповещения о простое
        /// </summary>
        /// <returns>Наблюдатель готов: true; пустой носитель или отказ основы — «Отказ» и false</returns>
        /// <exception cref="Exception">Исключение поставщика или основы уходит в контур процесса — «Отказ»</exception>
        internal static bool Create()
        {
            var observer = new ObserverPawn();
            BattleController.Data.SetObserver(observer);
            BattleRoster.Instance.Rebuild();

            for (var i = 0; i < Providers.Count; i++)
            {
                var carrier = Providers[i].CreateCarrier();
                if (carrier == null)
                    return Fail($"поставщик носителя Наблюдателя №{i} вернул пустой носитель");
                if (!observer.FillCarrier(carrier, CarrierStatus.Active))
                    return Fail($"носитель поставщика №{i} не подключился к Наблюдателю");
            }

            return observer.Init() || Fail("подготовка основы Наблюдателя отклонена");
        }

        /// <summary>
        /// Корень от Наблюдателя: передача в постановку корня основы без решений боя. Предусловия (этап «бой», вход
        /// вне рассылки и шага боя) проверяет контроллер боя
        /// </summary>
        /// <param name="executor">Носитель вызывающей системы на Наблюдателе</param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="targets">Цели — пешки основного индекса</param>
        /// <param name="executorData">Данные исполнителя — первая запись журнала кадра; null — без записи</param>
        /// <param name="onComplete">Продолжение вызвавшего; может отсутствовать</param>
        /// <returns>Ссылка на корень; пусто — Наблюдателя нет или отказ проверок основы (ошибка в лог)</returns>
        internal static RootView PlaceRoot(ILogicCarrier executor, string callKind, IReadOnlyList<BasePawn> targets,
            object executorData, Action<ImpactRootLog> onComplete)
        {
            var observer = BattleController.Data.Observer;
            if (observer != null)
                return observer.PlaceRoot(executor, callKind, targets, executorData, WithReport(callKind, onComplete));

            BattleTools.Error("Корень от Наблюдателя отклонён: Наблюдателя в этом бою нет.");
            return null;
        }

        /// <summary>
        /// Корень от Наблюдателя без адресата: фактическая цель — сам Наблюдатель, знак «пешки-адресата нет».
        /// Предусловия проверяет контроллер боя
        /// </summary>
        /// <param name="executor">Носитель вызывающей системы на Наблюдателе</param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="executorData">Данные исполнителя — первая запись журнала кадра; null — без записи</param>
        /// <param name="onComplete">Продолжение вызвавшего; может отсутствовать</param>
        /// <returns>Ссылка на корень; пусто — Наблюдателя нет или отказ проверок основы (ошибка в лог)</returns>
        internal static RootView PlaceSelfRoot(ILogicCarrier executor, string callKind, object executorData,
            Action<ImpactRootLog> onComplete)
        {
            var observer = BattleController.Data.Observer;
            if (observer != null)
                return observer.PlaceRoot(executor, callKind, new BasePawn[] { observer }, executorData,
                    WithReport(callKind, onComplete));

            BattleTools.Error("Корень от Наблюдателя без адресата отклонён: Наблюдателя в этом бою нет.");
            return null;
        }

        /// <summary>
        /// Продолжение корня с рассылкой его журнала: сначала рассылка, потом продолжение вызвавшего. Корень превью —
        /// без рассылки
        /// </summary>
        private static Action<ImpactRootLog> WithReport(string callKind, Action<ImpactRootLog> onComplete)
        {
            if (BattleBus.IsPreview)
                return onComplete;

            return log =>
            {
                var exception = BattleBus.NotifyObserverRootCompleted(log);
                if (exception != null)
                    BattleFaultController.Fail(BattleFailureSource.BattleException,
                        $"подписчик корня Наблюдателя «{callKind}» бросил исключение", exception);
                onComplete?.Invoke(log);
            };
        }

        private static bool Fail(string text)
        {
            BattleFaultController.Fail(BattleFailureSource.BattleException, $"создание Наблюдателя: {text}", null);
            return false;
        }

        private static bool Refuse(string message)
        {
            BattleTools.Error(message);
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => Providers.Clear();
    }
}
