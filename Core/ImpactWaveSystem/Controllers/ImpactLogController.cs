using System;
using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Сборка неизменяемых снимков лога: изменение поля, запись кадра, лог корня. Все коллекции снимков — свежие
    /// массивы-копии, не рабочие списки ядра.
    /// </summary>
    internal static class ImpactLogController
    {
        /// <summary>
        /// Изменение поля за кадр: значение до, копия записей в накопитель, значение после. В запись кадра попадает
        /// только изменённое поле — поле хотя бы с одной записью за кадр; иначе <c>false</c>.
        /// </summary>
        /// <param name="field">Поле — уже после закрытия кадра, до очистки его записей.</param>
        /// <param name="valueBefore">Значение поля до закрытия кадра.</param>
        /// <param name="change">Изменение поля; при <c>false</c> — значение по умолчанию.</param>
        internal static bool TryCreateFieldChange(ImpactField field, long valueBefore, out ImpactFieldChange change)
        {
            if (field.Edits.Count == 0)
            {
                change = default;
                return false;
            }

            change = new ImpactFieldChange(field, valueBefore, field.Edits.ToArray(), field.Value);
            return true;
        }

        /// <summary>Запись закрытого кадра. Автор — подпись последнего звена цепочки; у корневого кадра <c>null</c>.</summary>
        /// <param name="frame">Кадр.</param>
        /// <param name="changes">Изменения полей кадра.</param>
        /// <param name="droppedAuthors">Подписи авторов запросов, отброшенных по цепочке.</param>
        internal static ImpactFrameRecord CreateFrameRecord(ImpactFrame frame, List<ImpactFieldChange> changes,
            List<object> droppedAuthors)
        {
            var targets = new IImpactParticipant[frame.Targets.Count];
            for (var i = 0; i < targets.Length; i++)
                targets[i] = frame.Targets[i];

            return new ImpactFrameRecord(frame.Depth, frame.Chain.Signature, frame.Source, targets, frame.Metadata,
                changes.ToArray(), droppedAuthors.ToArray());
        }

        /// <summary>Лог корня для выдачи.</summary>
        /// <param name="status">Статус корня — один из трёх итоговых.</param>
        /// <param name="records">Записи закрытых кадров по порядку.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Статус не присвоен или неизвестен — внутренняя ошибка оркестратора.
        /// </exception>
        internal static ImpactRootLog CreateRootLog(RootStatus status, List<ImpactFrameRecord> records)
        {
            if (status <= RootStatus.None || status > RootStatus.Cancelled)
                throw new ArgumentOutOfRangeException(nameof(status), status, "Root log issued without a final status.");

            return new ImpactRootLog(status, records.ToArray());
        }
    }
}
