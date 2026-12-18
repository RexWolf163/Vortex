using System;
using System.Globalization;
using System.Text;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Правило вывода отчёта и чисел кадров действия в лог по порогу лога (отклонение О-58): факты не подробнее
    /// порога; итоги меток — уровень «Главное»; вклады и коррекции — «Подробно». Одна запись лога на действие; текст
    /// строится только для того, что проходит порог.
    /// </summary>
    /// <remarks>
    /// Формат строки: «номер · вид · автор · цель/поле · числа ×100 как 0,00». Зовёт владелец после действия (после
    /// исключения — сначала <see cref="ReportController.TakeReport"/>). Журнала боя (внешний, фильтрует сам), записи
    /// отчёта и событий здесь нет. В модели ничего не пишет. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class ReportLogOutput
    {
        /// <summary>
        /// Вывести отчёт действия и числа кадров в лог одной записью по порогу лога из настроек
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <exception cref="InvalidOperationException">Расчёт не завершён: контекст испорчен, а отчёт не помечен
        /// неполным</exception>
        public static void PrintToLog(this CalculationContext ctx)
        {
            var report = ctx.Report;
            if (ctx.IsCorrupted && !report.IsIncomplete)
                throw new InvalidOperationException(
                    "Вывод отчёта во время расчёта: после исключения сначала забрать отчёт (пометка «неполный»).");

            var threshold = ctx.Levels.LogThreshold;
            var text = new StringBuilder();
            text.Append("Отчёт действия «").Append(report.ActionTag).Append('»');
            if (report.IsIncomplete)
                text.Append(" (неполный)");

            for (var i = 0; i < report.Count; i++)
            {
                var fact = report.Get(i);
                if (fact.Level <= threshold)
                    AppendFact(text, fact);
            }

            for (var i = 0; i < ctx.Roots.Count; i++)
                AppendFrame(text, ctx.Roots[i], threshold);

            Log.Print(LogLevel.Common, text.ToString(), null);
        }

        private static void AppendFact(StringBuilder text, in Fact fact)
        {
            text.AppendLine().Append(fact.Number.ToString(CultureInfo.InvariantCulture)).Append(" · ")
                .Append(fact.Kind);
            if (fact.Kind == FactKind.DomainFact)
                text.Append(" «").Append(fact.DomainKey).Append('»');
            text.Append(" · ").Append(fact.Author.ToString());
            if (fact.Target != null)
                text.Append(" · ").Append(fact.Target);
            if (fact.PresetId != null)
                text.Append(" · пресет ").Append(fact.PresetId);
            if (fact.Kind == FactKind.ChanceRoll)
                text.Append(" · шанс ").Append(Number(fact.Roll.Chance)).Append(" выпало ")
                    .Append(Number(fact.Roll.Value)).Append(fact.Roll.Success ? " успех" : " неуспех");
        }

        private static void AppendFrame(StringBuilder text, ReactionFrame frame, FactLevel threshold)
        {
            for (var i = 0; i < frame.OutcomeCount; i++)
            {
                var outcome = frame.GetOutcome(i);
                text.AppendLine().Append("итог · ").Append(outcome.Target).Append('/')
                    .Append(outcome.Field.Config.Key).Append(" · ").Append(outcome.Tag).Append(" · ")
                    .Append(Number(outcome.Raw)).Append(" → ").Append(Number(outcome.Result));
                if (outcome.Cancelled)
                    text.Append(" · отменено");
            }

            if (FactLevel.Detail <= threshold)
                for (var i = 0; i < frame.AccumulatorCount; i++)
                    AppendAccumulator(text, frame.GetAccumulator(i));

            for (var i = 0; i < frame.ChildCount; i++)
                AppendFrame(text, frame.GetChild(i), threshold);
        }

        private static void AppendAccumulator(StringBuilder text, FieldAccumulator acc)
        {
            for (var i = 0; i < acc.ContributionCount; i++)
            {
                var contribution = acc.GetContribution(i);
                text.AppendLine().Append("вклад · ").Append(contribution.Author.ToString()).Append(" · ")
                    .Append(acc.Target).Append('/').Append(acc.Field.Config.Key).Append(" · ")
                    .Append(contribution.Tag).Append(" · ").Append(Number(contribution.Amount));
                if (contribution.Clean)
                    text.Append(" · чистый");
            }

            for (var i = 0; i < acc.CorrectionCount; i++)
            {
                var correction = acc.GetCorrection(i);
                text.AppendLine().Append("коррекция ").Append(correction.Type).Append(" · ")
                    .Append(correction.Author.ToString()).Append(" · ").Append(acc.Target).Append('/')
                    .Append(acc.Field.Config.Key).Append(" · ").Append(correction.AllTags ? "все" : correction.Tag);
                if (correction.Type != CorrectionType.Cancel)
                    text.Append(" · ").Append(Number(correction.Value)).Append(" × ")
                        .Append(Number(correction.Coefficient));
            }
        }

        /// <summary>
        /// Значение ×100 строкой «0,00». Формат дробной части «00» опирается на <see cref="FixedPoint.Scale"/> == 100
        /// </summary>
        private static string Number(long value)
        {
            var abs = Math.Abs(value);
            return (value < 0 ? "-" : string.Empty) +
                   (abs / FixedPoint.Scale).ToString(CultureInfo.InvariantCulture) + "," +
                   (abs % FixedPoint.Scale).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
