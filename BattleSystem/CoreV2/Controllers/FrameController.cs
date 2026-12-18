using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Листовые операции логики в открытом кадре: вклад (поиск или регистрация накопителя поля в кадре), коррекция
    /// накопителя, постановка отложенного срабатывания своего слота — с проверкой открытого кадра, матрицы записи и
    /// настройки поля и с подстановкой автора текущего вызова (И-П2, И-Л2; отклонения О-21, О-64).
    /// </summary>
    /// <remarks>
    /// Автор в структуре логики не учитывается: операция пересобирает вклад и коррекцию публичными фабриками с автором
    /// вершины стека вызовов — подделать цепочку источников нельзя. Открытия, закрытия и сведения кадра и исполнения
    /// отложенных здесь нет — <see cref="CalculationRunController"/>. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class FrameController
    {
        /// <summary>
        /// Внести вклад в накопитель поля цели в текущем кадре. Накопитель создаётся при первом вкладе в поле и
        /// регистрируется в кадре
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="target">Цель — модель, которой принадлежит поле</param>
        /// <param name="field">Поле цели</param>
        /// <param name="contribution">Вклад; автор подставляется из текущего вызова</param>
        /// <remarks>
        /// Только внутри вызова и кадра; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="ArgumentException">Пустой вклад (<c>default</c>)</exception>
        /// <exception cref="ArgumentNullException">Цель или поле — null</exception>
        /// <exception cref="InvalidOperationException">Кадра нет; вид обращения не допускает вкладов; поле не
        /// настроено; накопитель поля не из текущего кадра или принадлежит другой цели; накопитель запечатан</exception>
        public static void Contribute(this CalculationContext ctx, object target, ParameterField field,
            in Contribution contribution)
        {
            if (contribution.Tag == null)
                throw new ArgumentException("Пустой вклад (default) — метка не задана.", nameof(contribution));
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            if (field == null)
                throw new ArgumentNullException(nameof(field));
            var frame = RequireFrame(ctx, "вклад");
            CallWriteMatrix.RequireContributions(ctx);
            if (!field.IsConfigured)
                throw new InvalidOperationException("Вклад: поле параметра не настроено (О-29).");

            var authored = new Contribution(contribution.Amount, ctx.CurrentAuthor, contribution.Tag,
                contribution.Clean);
            var acc = field.Accumulator;
            if (acc == null)
            {
                acc = AccumulatorController.Create(field, target);
                frame.Accumulators.Add(acc);
                field.AttachAccumulator(acc);
            }
            else
            {
                RequireInFrame(frame, acc, "вклад");
                if (!ReferenceEquals(acc.Target, target))
                    throw new InvalidOperationException(
                        $"Вклад: накопитель поля «{field.Config.Key}» принадлежит другой цели.");
            }

            acc.Accept(authored);
        }

        /// <summary>
        /// Внести коррекцию в накопитель поля в текущем кадре (реакция update). У поля должен быть накопитель
        /// текущего кадра — логика проверяет <see cref="ParameterField.Accumulator"/> до вызова
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="field">Поле с накопителем текущего кадра</param>
        /// <param name="correction">Коррекция; автор подставляется из текущего вызова</param>
        /// <remarks>
        /// Только внутри вызова и кадра; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="ArgumentException">Пустая коррекция (<c>default</c>)</exception>
        /// <exception cref="ArgumentNullException">Поле — null</exception>
        /// <exception cref="InvalidOperationException">Кадра нет; вид обращения не допускает коррекций; у поля нет
        /// накопителя или он не из текущего кадра; накопитель запечатан</exception>
        public static void Correct(this CalculationContext ctx, ParameterField field, in Correction correction)
        {
            if (!correction.AllTags && correction.Tag == null)
                throw new ArgumentException("Пустая коррекция (default) — адресат не задан.", nameof(correction));
            if (field == null)
                throw new ArgumentNullException(nameof(field));
            var frame = RequireFrame(ctx, "коррекция");
            CallWriteMatrix.RequireCorrections(ctx);
            var acc = field.Accumulator;
            if (acc == null)
                throw new InvalidOperationException(
                    $"Коррекция: у поля «{field.Config.Key}» нет накопителя в текущем кадре.");
            RequireInFrame(frame, acc, "коррекция");
            acc.Accept(Reauthor(correction, ctx.CurrentAuthor));
        }

        /// <summary>
        /// Поставить отложенное срабатывание своего слота: капсула, носитель, слот и автор — текущего вызова; цели —
        /// копией (известное выделение). Исполняется дочерним кадром после закрытия текущего
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="source">Источник воздействия</param>
        /// <param name="targets">Цели воздействия; копируются</param>
        /// <remarks>
        /// Только внутри вызова и кадра; владелец — внутри своего корневого кадра
        /// (<see cref="CalculationRunController.RunRoot"/>).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Источник, цели или элемент целей — null</exception>
        /// <exception cref="InvalidOperationException">Кадра нет; вид или режим не допускают отложенных вызовов
        /// (И-Р8); текущий вызов — вызов владельца (без логики)</exception>
        public static void QueueTrigger(this CalculationContext ctx, object source, IReadOnlyList<object> targets)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
            var frame = RequireFrame(ctx, "отложенный вызов");
            CallWriteMatrix.RequireDeferred(ctx);
            CallModeRules.Require(ctx.Mode, ctx.Paused, CallKind.Trigger);
            var top = ctx.TopCall();
            if (!top.IsLogic)
                throw new InvalidOperationException("Отложенный вызов: у вызова владельца нет своего слота.");

            var author = top.Author;
            var copy = new object[targets.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = targets[i] ?? throw new ArgumentNullException(nameof(targets), $"Цель №{i} — null.");
            frame.Deferred.Add(new DeferredCall(author, top.Capsule, top.Logic.SlotId, source, copy, frame));
            ctx.AddFact(FactKind.DeferredQueued, author, top.Logic.Key, source, null, top.CarrierId, null);
        }

        /// <summary>
        /// Накопитель поля зарегистрирован в кадре (линейный поиск по ссылке); иначе — исключение: поле держит
        /// накопитель чужого кадра
        /// </summary>
        /// <param name="frame">Текущий кадр</param>
        /// <param name="acc">Накопитель, привязанный к полю</param>
        /// <param name="operation">Операция — для текста отказа</param>
        /// <exception cref="InvalidOperationException">Накопителя нет в кадре</exception>
        internal static void RequireInFrame(ReactionFrame frame, FieldAccumulator acc, string operation)
        {
            var accumulators = frame.Accumulators;
            for (var i = 0; i < accumulators.Count; i++)
                if (ReferenceEquals(accumulators[i], acc))
                    return;
            throw new InvalidOperationException(
                $"Операция «{operation}»: накопитель поля «{acc.Field.Config.Key}» не принадлежит текущему кадру.");
        }

        private static ReactionFrame RequireFrame(CalculationContext ctx, string operation)
        {
            var frame = ctx.Current;
            if (frame == null)
                throw new InvalidOperationException($"Операция «{operation}» вне кадра (И-П2).");
            return frame;
        }

        private static Correction Reauthor(in Correction correction, LogicAuthor author) => correction.Type switch
        {
            CorrectionType.Additive => correction.AllTags
                ? Correction.AdditiveAll(correction.Value, correction.Coefficient, author)
                : Correction.Additive(correction.Value, correction.Coefficient, correction.Tag, author),
            CorrectionType.Multiplicative => correction.AllTags
                ? Correction.MultiplicativeAll(correction.Value, correction.Coefficient, author)
                : Correction.Multiplicative(correction.Value, correction.Coefficient, correction.Tag, author),
            CorrectionType.Cancel => correction.AllTags
                ? Correction.CancelAll(author)
                : Correction.Cancel(correction.Tag, author),
            _ => throw new ArgumentOutOfRangeException(nameof(correction), correction.Type,
                "Неизвестный тип коррекции.")
        };
    }
}
