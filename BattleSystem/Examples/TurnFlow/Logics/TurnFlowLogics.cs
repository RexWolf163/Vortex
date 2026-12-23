using System;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Logics
{
    /// <summary>
    /// Логика нового отсчёта: в капсуле волны расстановки или начала хода пишет цели отсчёт по формуле из данных
    /// исполнителя. Служебная логика пакета: в слот-списки не входит, не сериализуется, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// Формула читает игровые значения цели в кадре. Ответ меньше 1, нет данных или формулы — исключение: сбой расчёта,
    /// бой уходит в «Отказ».
    /// </remarks>
    internal sealed class NewCountdownLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly NewCountdownLogic Instance = new();

        private NewCountdownLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => typeof(IImpersonalSource);

        /// <inheritdoc />
        public override Type TargetType => typeof(ExamplePawn);

        /// <inheritdoc />
        public override string Description => "Новый отсчёт хода по формуле темпа (служебная логика очереди ходов).";

        /// <summary>Записать цели новый отсчёт</summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Нет данных или формулы; ответ формулы меньше 1</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var data = TurnWaveJournal.Read<NewCountdownData>(context.Metadata);
            if (data.Formula == null)
                throw new InvalidOperationException("Новый отсчёт: формула отсчёта не задана.");

            var target = context.Target;
            var countdown = data.Formula.Calculate(key => target.GetParameter(key).ValueInFrame());
            if (countdown < 1)
                throw new InvalidOperationException(
                    $"Новый отсчёт пешки {target}: формула {data.Formula.GetType().Name} дала {countdown} — меньше 1.");

            target.GetParameter(ExampleParameterKeys.Countdown).WriteValueTarget(countdown * FixedPoint.Scale, context);
        }
    }

    /// <summary>
    /// Логика сдвига времени: в капсуле волны сдвига вычитает из отсчёта цели сумму из данных исполнителя. Служебная
    /// логика пакета, один общий экземпляр.
    /// </summary>
    internal sealed class TimeAdvanceLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly TimeAdvanceLogic Instance = new();

        private TimeAdvanceLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => typeof(IImpersonalSource);

        /// <inheritdoc />
        public override Type TargetType => typeof(ExamplePawn);

        /// <inheritdoc />
        public override string Description => "Сдвиг времени: минус сумма из отсчёта (служебная логика очереди ходов).";

        /// <summary>Вычесть сумму из отсчёта цели</summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Нет данных исполнителя</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var data = TurnWaveJournal.Read<TimeAdvanceData>(context.Metadata);
            var countdown = context.Target.GetParameter(ExampleParameterKeys.Countdown);
            countdown.WriteValueTarget(countdown.ValueInFrame() - data.Amount, context);
        }
    }

    /// <summary>Чтение данных исполнителя волны хода из журнала кадра</summary>
    internal static class TurnWaveJournal
    {
        /// <summary>Данные исполнителя кадра нужного типа</summary>
        /// <typeparam name="T">Тип данных</typeparam>
        /// <param name="metadata">Метаданные кадра</param>
        /// <exception cref="InvalidOperationException">Данных нет или они другого типа</exception>
        internal static T Read<T>(CallMetadata metadata) where T : class
        {
            foreach (var record in metadata.Journal)
            foreach (var tag in record.Tags)
                if (string.Equals(tag, JournalTags.PlacementData, StringComparison.Ordinal))
                    return record.Content as T ?? throw new InvalidOperationException(
                        $"Волна «{metadata.CallKind}»: данные исполнителя — не {typeof(T).Name}.");

            throw new InvalidOperationException($"Волна «{metadata.CallKind}»: данных исполнителя нет.");
        }
    }
}
