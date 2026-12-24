using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Набор носителей пешки: записи набора (носитель, членство, корень наложения, идущий переход), смена членства, поиск
    /// записи, правило «членство допускает вид». Членство хранит только запись. Внутренние шаги команд контроллера пешки
    /// и делегата: когда их можно вызывать — решают они. Действующие и отключённые записи меняются только между корнями
    /// (делегат, заполнение); призрак добавляется и убирается и посреди кадра (<c>AttachCarrier</c>, <c>RejectGhost</c> из
    /// логики) — поэтому открытый набор пешки живой, а не снимок. Список полей пешки для
    /// ImpactWave — у контроллера полей пешки; перестройки реакций здесь нет.
    /// </summary>
    internal static class CarrierSetController
    {
        /// <summary>Добавить запись носителя в конец набора</summary>
        /// <returns>Запись; null — носитель пуст, уже подключён или его поля некорректны (ошибка в лог)</returns>
        internal static CarrierEntry AddCarrier(this BasePawn pawn, ILogicCarrier carrier, CarrierStatus status)
        {
            if (carrier == null || pawn.IndexOfCarrier(carrier) >= 0)
            {
                BattleBaseTools.Error($"Носитель {carrier} пуст или уже подключён к пешке {pawn}.");
                return null;
            }

            if (!pawn.CheckCarrierFields(carrier))
                return null;

            var entry = new CarrierEntry(carrier, status);
            pawn.CarrierEntries.Add(entry);
            CarrierNotifyController.MarkChanged(pawn);
            return entry;
        }

        /// <summary>Убрать запись носителя из набора</summary>
        /// <returns>Убран; нет — не подключён (ошибка в лог)</returns>
        internal static bool RemoveCarrier(this BasePawn pawn, ILogicCarrier carrier)
        {
            var index = pawn.IndexOfCarrier(carrier);
            if (index < 0)
            {
                BattleBaseTools.Error($"Носитель {carrier} не подключён к пешке {pawn}.");
                return false;
            }

            pawn.CarrierEntries.RemoveAt(index);
            CarrierNotifyController.MarkChanged(pawn);
            return true;
        }

        /// <summary>Убрать саму запись из набора (по ссылке на запись, не на носитель)</summary>
        /// <returns>Убрана; нет — записи уже нет в наборе</returns>
        internal static bool RemoveEntry(this BasePawn pawn, CarrierEntry entry)
        {
            if (!pawn.CarrierEntries.Remove(entry))
                return false;

            CarrierNotifyController.MarkChanged(pawn);
            return true;
        }

        /// <summary>Запись в наборе пешки (по ссылке на запись)</summary>
        internal static bool ContainsEntry(this BasePawn pawn, CarrierEntry entry) => pawn.CarrierEntries.Contains(entry);

        /// <summary>
        /// Запись в членстве, которое допускает вид: наложение и эффекты наложения — призрак с этим корнем наложения;
        /// снятие и эффекты снятия — «действует» или «отключён»; отключение — «действует»; включение — «отключён»;
        /// остальные (потребительские) виды — только «действует»: призрак и отключённый не считаются
        /// </summary>
        /// <param name="entry">Запись набора</param>
        /// <param name="callKind">Вид корня или кадра</param>
        /// <param name="root">Корень (для наложения); у команды до постановки — не нужен</param>
        internal static bool IsExpectedFor(this CarrierEntry entry, string callKind, RootView root) =>
            callKind switch
            {
                CallKinds.Apply or CallKinds.ApplyEffects =>
                    entry.Status == CarrierStatus.Ghost && ReferenceEquals(entry.ApplyRoot, root),
                CallKinds.Remove or CallKinds.RemoveEffects => entry.Status is CarrierStatus.Active or CarrierStatus.Disabled,
                CallKinds.Disable => entry.Status == CarrierStatus.Active,
                CallKinds.Enable => entry.Status == CarrierStatus.Disabled,
                _ => entry.Status == CarrierStatus.Active
            };

        /// <summary>
        /// Сменить членство записи; выход из призрака отпускает корень наложения — он нужен только для проверки
        /// наложения, а держать метаданные прошлого корня действующему носителю незачем
        /// </summary>
        internal static void SetStatus(this BasePawn pawn, CarrierEntry entry, CarrierStatus status)
        {
            if (entry.Status == CarrierStatus.Ghost && status != CarrierStatus.Ghost)
                entry.ApplyRoot = null;
            entry.Status = status;
            CarrierNotifyController.MarkChanged(pawn);
        }

        /// <summary>Запись получила идущий переход — ставит капсула корня наложения или снятия</summary>
        internal static void SetTransitionRoot(this CarrierEntry entry, RootView root) => entry.TransitionRoot = root;

        /// <summary>Переход записи закончен — сбрасывает делегат</summary>
        internal static void ClearTransitionRoot(this CarrierEntry entry) => entry.TransitionRoot = null;

        /// <summary>Запись носителя в наборе пешки, если подключён (по ссылке)</summary>
        internal static CarrierEntry FindEntry(this BasePawn pawn, ILogicCarrier carrier)
        {
            var index = pawn.IndexOfCarrier(carrier);
            return index >= 0 ? pawn.CarrierEntries[index] : null;
        }

        /// <summary>Носитель подключён к пешке (по ссылке)</summary>
        internal static bool Contains(this BasePawn pawn, ILogicCarrier carrier) => pawn.IndexOfCarrier(carrier) >= 0;

        /// <summary>
        /// Поля носителя пригодны для пешки: собственные поля без пустых и повторов, ни одно не совпадает с полями пешки
        /// (параметры, носители набора, счётчики) — в том числе ещё не опубликованными в списке для ImpactWave.
        /// Нарушение — ошибка в лог
        /// </summary>
        private static bool CheckCarrierFields(this BasePawn pawn, ILogicCarrier carrier)
        {
            var taken = new HashSet<ImpactField>(pawn.EnumerateFields(), ReferenceEqualityComparer.Instance);
            var own = new HashSet<ImpactField>(ReferenceEqualityComparer.Instance);
            var managed = carrier.ManagedFields;
            if (managed == null)
            {
                BattleBaseTools.Error($"Носитель {carrier}: список собственных полей не задан.");
                return false;
            }

            foreach (var field in managed)
            {
                if (field == null || taken.Contains(field) || !own.Add(field))
                {
                    BattleBaseTools.Error($"Носитель {carrier}: собственное поле пусто, повторяется или уже занято.");
                    return false;
                }
            }

            return true;
        }

        private static int IndexOfCarrier(this BasePawn pawn, ILogicCarrier carrier)
        {
            for (var i = 0; i < pawn.CarrierEntries.Count; i++)
                if (ReferenceEquals(pawn.CarrierEntries[i].Carrier, carrier))
                    return i;
            return -1;
        }
    }
}
