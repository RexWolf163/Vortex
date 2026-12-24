using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Слоты превью полей и счётчиков: запись в слот с занятием и снятие всех занятых. Единственный писатель слотов,
    /// отметок «слот занят» и списков <see cref="ImpactPreviewSlots"/>.
    /// </summary>
    internal static class ImpactPreviewSlotController
    {
        /// <summary>Записать значение в слот поля; свободный слот занимается.</summary>
        internal static void WritePreview(this ImpactField field, long value)
        {
            field.Preview = value;
            if (field.IsPreviewTaken)
                return;

            field.IsPreviewTaken = true;
            ImpactPreviewSlots.Fields.Add(field);
        }

        /// <summary>Записать число в слот счётчика; свободный слот занимается.</summary>
        internal static void WritePreview(this ImpactCounter counter, int value)
        {
            counter.Preview = value;
            if (counter.IsPreviewTaken)
                return;

            counter.IsPreviewTaken = true;
            ImpactPreviewSlots.Counters.Add(counter);
        }

        /// <summary>Снять все занятые слоты: поля и счётчики снова читаются настоящими.</summary>
        internal static void ReleaseAll()
        {
            foreach (var field in ImpactPreviewSlots.Fields)
                field.IsPreviewTaken = false;
            ImpactPreviewSlots.Fields.Clear();

            foreach (var counter in ImpactPreviewSlots.Counters)
                counter.IsPreviewTaken = false;
            ImpactPreviewSlots.Counters.Clear();
        }
    }
}
