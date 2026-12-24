using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Учёт действия: наборы счётчиков пешек (подключение по снимку доступных пешек и недостающих, снятие на конце), идущие корни
    /// и конец действия. Поля пешек публикуются через отложенную публикацию (вне кадра — сразу).
    /// </summary>
    internal static class ActionController
    {
        /// <summary>Подключить наборы счётчиков действия пешкам, у которых их нет</summary>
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
            }
        }

        /// <summary>Снять наборы действия с перечисленных пешек — откат подключения</summary>
        internal static void DetachCounters(BattleAction action, List<BasePawn> pawns)
        {
            foreach (var pawn in pawns)
                Detach(action, pawn);
        }

        /// <summary>Корень поставлен в действие; действие превью с этого момента следит за признаком</summary>
        internal static void RootPlaced(BattleAction action)
        {
            PreviewController.Watch(action);
            action.RunningRoots++;
        }

        /// <summary>
        /// Корень не поставлен — откат учёта, без конца действия. Новое действие осталось без корней — за признаком оно
        /// больше не следит
        /// </summary>
        internal static void RootWithdrawn(BattleAction action)
        {
            Release(action);
            if (action.RunningRoots == 0)
                PreviewController.Unwatch(action);
        }

        /// <summary>
        /// Корень прошёл делегат: −1 идущий; стало 0 — конец действия: наборы сняты с пешек (поля пересобраны), учёт
        /// очищен, «завершено», рассылка. За признаком превью действие следит до конца рассылки: опустил признак один из
        /// её подписчиков — остальные видят действие отменённым, у них <c>Value</c> уже настоящее
        /// </summary>
        internal static void RootDone(BattleAction action)
        {
            Release(action);
            if (action.RunningRoots > 0)
                return;

            var pawns = new List<BasePawn>(action.Counters.Keys);
            foreach (var pawn in pawns)
                Detach(action, pawn);
            PreviewController.CancelIfLowered(action);
            action.Complete();
            try
            {
                action.CallOnCompleted();
            }
            finally
            {
                PreviewController.Unwatch(action);
            }
        }

        /// <summary>−1 идущий корень</summary>
        private static void Release(BattleAction action)
        {
            if (action.RunningRoots <= 0)
                throw new InvalidOperationException("Снятие с учёта корня, которого у действия нет.");
            action.RunningRoots--;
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
