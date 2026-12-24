using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Признак превью: чтение для шины и переходы — подъём и опускание с удалением корней.
    /// </summary>
    /// <remarks>
    /// Корни боя и корни превью не сосуществуют: поднять признак можно, только пока нет ни текущего, ни ожидающих
    /// корней; опускание удаляет все. «Корней нет» проверяется по самим корням, а не по занятости: после опускания она
    /// держится до ближайшего кадра приложения, а превью можно начать снова сразу после возврата из опускания. Из самих
    /// рассылок — об опускании, «отменён» и о снятии сбоя — подъём отклоняется.
    /// </remarks>
    internal static partial class ImpactWaveController
    {
        /// <summary>Признак превью; обращение через контроллер гарантирует, что владелец ему уже назначен.</summary>
        internal static BoolData Preview => ImpactWaveState.Preview;

        /// <summary>
        /// Поднять или опустить признак превью. Недопустимый переход — ошибка в лог и исключение, состояние прежнее.
        /// </summary>
        internal static void SetPreview(bool value)
        {
            if (value)
                RaisePreview();
            else
                LowerPreview();
        }

        /// <summary>
        /// Подъём: система готова, шаг кадра не идёт, признак опущен, рассылки об опускании и о снятии сбоя закончены,
        /// корней нет.
        /// </summary>
        private static void RaisePreview()
        {
            CheckReady();
            CheckOutsideFrameStep();
            if (ImpactWaveState.IsPreview)
                throw Fail(new InvalidOperationException("Preview raise rejected: preview is already raised."));
            if (ImpactWaveState.IsRaiseBlocked)
                throw Fail(new InvalidOperationException(
                    "Preview raise rejected: preview lowering or fault reset is still notifying its subscribers."));
            if (ImpactWaveState.CurrentRoot != null || ImpactWaveState.Queue.Count > 0)
                throw Fail(new InvalidOperationException(
                    "Preview raise rejected: a battle root is being computed or is waiting in the queue."));

            ImpactWaveState.Preview.Set(true, Key);
        }

        /// <summary>
        /// Опускание: корни сняты с учёта, слоты сняты, признак опущен с оповещением, затем обработчики удалённых корней
        /// получают лог «отменён» — и тогда, когда подписчик признака бросил исключение (оно уходит вызвавшему).
        /// Чужой код вызывается только после смены состояния; поднять признак из него нельзя, пока не выдан последний лог.
        /// </summary>
        /// <remarks>
        /// Готовность системы не проверяется: поднятый признак можно опустить всегда, кроме шага кадра и сбоя (из сбоя
        /// выводит его снятие). Удалённые корни были — разбор проснётся на ближайшем кадре приложения и перейдёт к
        /// корням, поставленным после опускания, или к простою.
        /// </remarks>
        private static void LowerPreview()
        {
            CheckNotFaulted();
            CheckOutsideFrameStep();
            if (!ImpactWaveState.IsPreview)
                throw Fail(new InvalidOperationException("Preview lowering rejected: preview is not raised."));

            var removed = RemoveRoots();
            ImpactPreviewSlotController.ReleaseAll();
            ImpactWaveState.IsRaiseBlocked = true;
            try
            {
                ImpactWaveState.Preview.Set(false, Key);
            }
            finally
            {
                foreach (var root in removed)
                    Deliver(root.OnLog, CreateLog(root, RootStatus.Cancelled));
                ImpactWaveState.IsRaiseBlocked = false;
            }
        }

        /// <summary>Снять с учёта все корни: текущий первым, затем ожидающие в порядке очереди.</summary>
        private static List<ImpactRoot> RemoveRoots()
        {
            var removed = new List<ImpactRoot>();
            if (ImpactWaveState.CurrentRoot != null)
                removed.Add(ImpactWaveState.CurrentRoot);
            removed.AddRange(ImpactWaveState.Queue);

            ImpactWaveState.CurrentRoot = null;
            ImpactWaveState.Queue.Clear();
            return removed;
        }

        /// <summary>Идёт шаг кадра — ошибка в лог и исключение: признак внутри кадра не меняется.</summary>
        private static void CheckOutsideFrameStep()
        {
            if (ImpactWaveState.IsFrameStep)
                throw Fail(new InvalidOperationException("Preview switching rejected: a frame is being computed."));
        }
    }
}
