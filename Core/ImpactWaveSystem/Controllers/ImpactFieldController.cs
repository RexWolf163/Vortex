using System.Linq;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Операции управляемого поля: запись в накопитель по правилам поля, сброс и чтение слота превью (для потребителя) и
    /// шаги оркестратора над полем (для ядра).
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Накопитель хранит изменение значения за кадр: при закрытии кадра он прибавляется к значению. Пустой накопитель — 0.
    /// Чтобы поставить значение ровно в X, в накопитель записывают X − <see cref="ImpactField.Value"/>.</item>
    /// <item>Запись в накопитель с пустой подписью, запись вне кадра (и обычного, и превью) и в сбое, а в фазе реакций —
    /// запись в накопитель со значением 0 отклоняются с ошибкой в лог. Фазу кадра операции записи читают из
    /// <see cref="ImpactWaveState.Phase"/>; ставит её расчёт кадра.</item>
    /// <item>Каждая принятая запись фиксируется в логе правок поля.</item>
    /// <item>Арифметика значений — соглашение потребителя; переполнение не проверяется.</item>
    /// </list>
    /// </remarks>
    public static class ImpactFieldController
    {
        /// <summary>Устанавливает накопитель поля.</summary>
        /// <param name="field">Поле.</param>
        /// <param name="value">Новое значение накопителя.</param>
        /// <param name="signature">Подпись автора записи; <c>null</c> — запись отклоняется.</param>
        /// <returns>Записано; нет — запись отклонена, ошибка в лог.</returns>
        public static bool SetAccumulator(this ImpactField field, long value, object signature)
        {
            if (!CanWrite(field, signature))
                return false;
            Write(field, value, signature);
            return true;
        }

        /// <summary>Добавляет к накопителю поля.</summary>
        /// <param name="field">Поле.</param>
        /// <param name="delta">Прибавка к накопителю.</param>
        /// <param name="signature">Подпись автора записи; <c>null</c> — запись отклоняется.</param>
        /// <returns>Записано; нет — запись отклонена, ошибка в лог.</returns>
        public static bool AddAccumulator(this ImpactField field, long delta, object signature)
        {
            if (!CanWrite(field, signature))
                return false;
            Write(field, field.Accumulator + delta, signature);
            return true;
        }

        /// <summary>
        /// Сбрасывает слот превью до настоящего значения — перед первым корнем превью. Внутри кадра и в сбое
        /// отклоняется с ошибкой в лог. Открытая область превью сбросу не мешает. На паузе идущего корня превью сброс не
        /// отклоняется: новым участникам он нужен, а сброс слотов тех, кого корень уже считает, испортит итог превью —
        /// отвечает вызывающий.
        /// </summary>
        /// <param name="field">Поле.</param>
        public static void ResetPreview(this ImpactField field)
        {
            if (CanResetPreview())
                field.Preview = field.StoredValue;
        }

        /// <summary>
        /// Слот превью — независимо от области: итог превью после его последнего корня. Изменение за превью — разница со
        /// значением, прочитанным вне области; она верна, пока после сброса слота не посчитан обычный корень с этим полем:
        /// он меняет значение, а слот остаётся прежним.
        /// </summary>
        /// <param name="field">Поле.</param>
        public static long GetPreview(this ImpactField field) => field.Preview;

        /// <summary>Сброс слота превью разрешён: кадр не идёт и сбоя нет. Иначе — ошибка в лог с причиной.</summary>
        internal static bool CanResetPreview()
        {
            var refusal = ImpactWaveState.PreviewRefusal;
            if (refusal == null)
                return true;

            ImpactWaveTools.Error($"ResetPreview rejected: {refusal}.");
            return false;
        }

        /// <summary>
        /// Проверяет, что накопитель пуст; непустой — ошибка в лог с подписями авторов записей и обнуление. Вызывается на
        /// старте кадра до очистки лога правок: ловит запись, которую капсула или реакция сделала в поле не участника
        /// своего кадра, и остаток кадра, сорванного исключением.
        /// </summary>
        internal static void CheckAndClearAccumulator(this ImpactField field)
        {
            if (field.Accumulator == 0)
                return;

            var authors = string.Join(", ", field.Edits.Select(edit => edit.Signature).Distinct());
            ImpactWaveTools.Error(
                $"Accumulator is not empty outside a frame ({field.Accumulator}, written by {authors}); cleared.");
            field.Accumulator = 0;
        }

        /// <summary>
        /// Закрытие кадра для поля: прибавляет накопитель к значению, в области превью — к слоту превью, и обнуляет
        /// накопитель.
        /// </summary>
        /// <returns>Значение до закрытия; в области превью — слот до закрытия.</returns>
        internal static long CommitAccumulator(this ImpactField field)
        {
            var before = field.Value;
            var after = before + field.Accumulator;
            if (ImpactWaveState.IsPreviewRead)
                field.Preview = after;
            else
                field.StoredValue = after;

            field.Accumulator = 0;
            return before;
        }

        /// <summary>Очищает лог записей в накопитель — на старте кадра и на закрытии после сборки изменения поля.</summary>
        internal static void ClearEdits(this ImpactField field)
        {
            field.Edits.Clear();
        }

        private static bool CanWrite(ImpactField field, object signature)
        {
            if (signature == null)
            {
                ImpactWaveTools.Error("Accumulator write rejected: empty signature.");
                return false;
            }

            if (!ImpactWaveState.IsInFrame)
            {
                ImpactWaveTools.Error($"Accumulator write rejected: no frame is being computed (author {signature}).");
                return false;
            }

            if (ImpactWaveState.Phase == FramePhase.Reactions && field.Accumulator == 0)
            {
                ImpactWaveTools.Error("Accumulator write rejected: zero accumulator in reactions phase.");
                return false;
            }

            return true;
        }

        private static void Write(ImpactField field, long after, object signature)
        {
            var before = field.Accumulator;
            field.Accumulator = after;
            field.Edits.Add(new ImpactEdit(signature, before, after));
        }
    }
}
