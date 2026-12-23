using System;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Controllers;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Учёт пробы — действия, которое считается в слотах превью: можно ли её начать, допустим ли вид корня, сброс слотов
    /// пешки, отмена боевым корнем, отметка испорченной. Единственный писатель идущей пробы и числа боевых корней.
    /// </summary>
    /// <remarks>
    /// Проба идёт одна и не пересекается с боевыми корнями. Следующую законно ставить из завершения прошлого действия
    /// (<see cref="BattleAction.OnCompleted"/>), хотя ImpactWave в этот момент ещё занят; из продолжения или завершения
    /// корня — нельзя: его действие ещё идёт. Итог пробы читают в завершении её действия — <c>GetPreview()</c> поля и
    /// счётчика; слоты живут до сброса следующей пробой.
    /// </remarks>
    public static class PreviewController
    {
        /// <summary>
        /// Пробу можно поставить сейчас. «Нет» — штатный ответ, не ошибка: боевое действие могли поставить посреди серии
        /// проб
        /// </summary>
        public static bool CanStart => GetObstacle() == null;

        /// <summary>
        /// Вид расчёта действия, которое запускают без присоединения к корню: изнутри пробы — всегда проба, иначе —
        /// запрошенный. Для составных команд: им вид нужен до первого корня. Сама постановка корня вид не подменяет —
        /// забытый вид у неё ошибка
        /// </summary>
        /// <param name="requested">Запрошенный вид</param>
        public static CalculationKind ResolveKind(CalculationKind requested) =>
            ImpactWaveBus.IsPreviewRead ? CalculationKind.Preview : requested;

        /// <summary>Подписка на снятие сбоя ImpactWave — при регистрации подсистем; повторная — без дублей</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SubscribeOnSessionStart()
        {
            ImpactWaveBus.OnFaultReset -= DropAccounting;
            ImpactWaveBus.OnFaultReset += DropAccounting;
        }

        /// <summary>
        /// Снятие сбоя ImpactWave: делегатов сорванных корней не будет — учёт пуст. Идущая проба испорчена и отменена:
        /// присоединить к ней корень уже нельзя; завершения у неё не будет, как и у боевого действия
        /// </summary>
        private static void DropAccounting()
        {
            var action = BaseState.PreviewAction;
            BaseState.PreviewAction = null;
            BaseState.LiveRoots = 0;
            if (action == null)
                return;

            action.Break();
            action.Cancel();
        }

        /// <summary>Что мешает начать пробу; null — ничего</summary>
        internal static string GetObstacle()
        {
            if (PawnCommandController.GetCommandObstacle() is { } obstacle)
                return obstacle;
            if (BaseState.Frame != null)
                return "идёт логика";
            if (ImpactWaveBus.IsFaulted)
                return "расчёт в сбое";
            if (BaseState.PreviewAction != null)
                return "идёт другая проба";
            if (ImpactWaveBus.IsPreviewRead)
                return "итог прошлой пробы ещё читается (открыта область превью)";
            return BaseState.LiveRoots > 0 ? "идёт боевое действие" : null;
        }

        /// <summary>
        /// Вид расчёта корня допустим: проба не ставится из боевого действия и только когда её можно начать; в пробе
        /// носители не накладываются, не снимаются, не отключаются и не включаются; изнутри пробы боевой корень не
        /// ставится. Нарушение — ошибка в лог
        /// </summary>
        /// <param name="joined">Действие, к которому присоединяется корень; null — корень начинает новое</param>
        /// <param name="kind">Запрошенный вид: у нового действия — его вид, у присоединённого корня вид задаёт действие</param>
        /// <param name="baseOwned">Ставит сама основа — команда носителя или подготовка</param>
        internal static bool CheckRoot(BattleAction joined, CalculationKind kind, bool baseOwned)
        {
            var actual = joined?.Kind ?? kind;
            if (actual == CalculationKind.Live)
            {
                if (kind == CalculationKind.Preview)
                {
                    BattleBaseTools.Error("Проба из боевого действия: вид расчёта у действия один.");
                    return false;
                }

                if (!ImpactWaveBus.IsPreviewRead)
                    return true;

                BattleBaseTools.Error("Боевой корень изнутри пробы (открыта область превью) не ставится.");
                return false;
            }

            if (baseOwned)
            {
                BattleBaseTools.Error("В пробе набор носителей и их статусы не меняются: команда отклонена.");
                return false;
            }

            if (joined != null || GetObstacle() is not { } obstacle)
                return true;

            BattleBaseTools.Error($"Проба не ставится: {obstacle}.");
            return false;
        }

        /// <summary>
        /// Проба неполна — запрос отклонил предел цепочки подписей или сорвался подписчик изнутри неё: отмечается
        /// испорченной, её корни считаются дальше. Боевое действие предел цепочки не портит (почему —
        /// <see cref="BattleAction.IsBroken"/>). Обрыв корня пределом волны отмечает делегат корня, у любого вида расчёта
        /// </summary>
        internal static void MarkIncomplete(BattleAction action)
        {
            if (action.Kind == CalculationKind.Preview)
                action.Break();
        }

        /// <summary>Корень действия поставлен: первый корень пробы делает её идущей, боевой — ещё один боевой</summary>
        internal static void RootPlaced(BattleAction action)
        {
            if (action.Kind == CalculationKind.Live)
            {
                BaseState.LiveRoots++;
                return;
            }

            if (BaseState.PreviewAction != null && !ReferenceEquals(BaseState.PreviewAction, action))
                throw new InvalidOperationException("Корень пробы при другой идущей пробе.");
            BaseState.PreviewAction = action;
        }

        /// <summary>Корень действия снят с учёта; у пробы не осталось корней — она больше не идёт</summary>
        internal static void RootWithdrawn(BattleAction action)
        {
            if (action.Kind == CalculationKind.Live)
                BaseState.LiveRoots--;
            else if (action.RunningRoots == 0 && ReferenceEquals(BaseState.PreviewAction, action))
                BaseState.PreviewAction = null;
        }

        /// <summary>
        /// Делегат корня оборван исключением. Боевое действие навсегда «идёт», корень снят с учёта: начать пробу это не
        /// мешает. Проба испорчена и отменена — остальные её корни не считаются, а сама она завершается как обычно
        /// </summary>
        internal static void RootLost(BattleAction action)
        {
            if (action.Kind == CalculationKind.Live)
            {
                BaseState.LiveRoots--;
                return;
            }

            action.Break();
            action.Cancel();
            ActionController.RootDone(action);
        }

        /// <summary>Отменить идущую пробу, если она есть</summary>
        internal static void CancelRunning() => BaseState.PreviewAction?.Cancel();

        /// <summary>
        /// Сбросить слоты превью пешки до настоящих значений: все поля и волновые счётчики. Только вне кадра
        /// </summary>
        internal static void ResetSlots(BasePawn pawn)
        {
            foreach (var field in pawn.EnumerateFields())
                field.ResetPreview();
            foreach (var counter in pawn.GetWaveCounters())
                counter.ResetPreview();
        }
    }
}
