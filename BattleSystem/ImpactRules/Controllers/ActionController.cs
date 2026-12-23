using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Учёт действия: наборы счётчиков пешек (подключение по снимку доступных пешек и недостающих, снятие на конце), идущие корни
    /// и конец действия. Поля пешек публикуются через отложенную публикацию (вне кадра — сразу).
    /// </summary>
    internal static class ActionController
    {
        /// <summary>
        /// Подключить наборы счётчиков действия пешкам, у которых их нет. У пробы пешка вместе с набором получает сброс
        /// слотов превью: набор даётся один раз за действие, поэтому до первого корня сбрасываются все доступные пешки, а
        /// по ходу — только появившиеся
        /// </summary>
        /// <param name="action">Действие</param>
        /// <param name="pawns">Пешки (снимок доступных пешек)</param>
        /// <param name="added">Пешки, получившие набор сейчас, — дописываются (для отката)</param>
        internal static void AttachMissingCounters(BattleAction action, IReadOnlyList<BasePawn> pawns,
            List<BasePawn> added)
        {
            foreach (var pawn in pawns)
            {
                if (action.Counters.ContainsKey(pawn))
                    continue;

                var counters = new PawnActionCounters(pawn);
                action.Counters.Add(pawn, counters);
                pawn.CounterSets.Add(counters);
                added?.Add(pawn);
                PendingFieldsController.Changed(pawn);
                if (action.Kind == CalculationKind.Preview)
                    PreviewController.ResetSlots(pawn);
            }
        }

        /// <summary>Снять наборы действия с перечисленных пешек — откат подключения</summary>
        internal static void DetachCounters(BattleAction action, List<BasePawn> pawns)
        {
            foreach (var pawn in pawns)
                Detach(action, pawn);
        }

        /// <summary>Корень поставлен в действие</summary>
        internal static void RootPlaced(BattleAction action)
        {
            PreviewController.RootPlaced(action);
            action.RunningRoots++;
        }

        /// <summary>Корень не поставлен — откат учёта, без конца действия</summary>
        internal static void RootWithdrawn(BattleAction action)
        {
            if (action.RunningRoots <= 0)
                throw new InvalidOperationException("Откат корня действия без поставленного корня.");
            action.RunningRoots--;
            PreviewController.RootWithdrawn(action);
        }

        /// <summary>
        /// Корень прошёл делегат: −1 идущий; стало 0 — конец действия: наборы сняты с пешек (поля пересобраны), учёт
        /// очищен, «завершено», рассылка: сначала подписчикам изнутри пробы, затем внешним
        /// </summary>
        internal static void RootDone(BattleAction action)
        {
            RootWithdrawn(action);
            if (action.RunningRoots > 0)
                return;

            var pawns = new List<BasePawn>(action.Counters.Keys);
            foreach (var pawn in pawns)
                Detach(action, pawn);
            action.Complete();
            if (action.TakeInsideSubscribers() is { } inside)
                CallInside(action, inside);
            action.CallOnCompleted();
        }

        /// <summary>
        /// Завершение пробы — подписчикам изнутри неё, в области превью. Исключение каждого — ошибка в лог и проба испорчена:
        /// остальные подписчики, в том числе внешние, завершение получают
        /// </summary>
        private static void CallInside(BattleAction action, Action<BattleAction> subscribers)
        {
            using var scope = ImpactWaveBus.OpenPreview();
            foreach (var subscriber in subscribers.GetInvocationList())
                try
                {
                    ((Action<BattleAction>)subscriber).Invoke(action);
                }
                catch (Exception exception)
                {
                    PreviewController.MarkIncomplete(action);
                    BattleBaseTools.Error($"Исключение подписчика завершения изнутри пробы: {exception}");
                }
        }

        private static void Detach(BattleAction action, BasePawn pawn)
        {
            if (!action.Counters.TryGetValue(pawn, out var counters))
                return;

            action.Counters.Remove(pawn);
            pawn.CounterSets.Remove(counters);
            PendingFieldsController.Changed(pawn);
        }
    }
}
