using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Расчёт шансов уклонения и крита и ответ проверки шанса: края без броска, между ними в бою — ровно один бросок, в
    /// пробе — «нет» и запись события. Правило «да» или «нет» по броску — в слоте настроек.
    /// </summary>
    internal static class ChanceController
    {
        /// <summary>Шанс уклонения в целых процентах; контракт — у операции шины</summary>
        internal static int GetDodgeChance(ExamplePawn target, int adjustment)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target), $"{nameof(GetDodgeChance)}: цель не задана.");

            var formula = CombatMathSettingsController.Get(nameof(GetDodgeChance)).DodgeChanceFormula;
            return Calculate(formula, formula.Calculate, target, ChanceModifierKeys.Dodge, adjustment,
                nameof(GetDodgeChance));
        }

        /// <summary>Шанс крита в целых процентах; контракт — у операции шины</summary>
        internal static int GetCritChance(ExamplePawn attacker, int adjustment)
        {
            if (attacker == null)
                throw new ArgumentNullException(nameof(attacker), $"{nameof(GetCritChance)}: атакующий не задан.");

            var formula = CombatMathSettingsController.Get(nameof(GetCritChance)).CritChanceFormula;
            return Calculate(formula, formula.Calculate, attacker, ChanceModifierKeys.Crit, adjustment,
                nameof(GetCritChance));
        }

        /// <summary>
        /// Общий расчёт шанса по удаче пешки, её прибавкам и поправке; у формул шанса разный смысл, но одинаковый вход
        /// </summary>
        /// <param name="formula">Формула — для отметки «считает» и текста отказа</param>
        /// <param name="calculate">Расчёт этой формулы: удача ×100, прибавки, поправка</param>
        /// <param name="pawn">Пешка, чьи удача и прибавки участвуют</param>
        /// <param name="additionsKey">Ключ прибавок</param>
        /// <param name="adjustment">Поправка способности</param>
        /// <param name="operation">Имя операции — для текста отказа</param>
        private static int Calculate(CombatRule formula, Func<long, int, int, int> calculate, ExamplePawn pawn,
            string additionsKey, int adjustment, string operation)
        {
            var luck = CharacteristicController.GetIndicator(pawn, ExampleParameterKeys.Luck, operation);
            var additions = ModifierSumController.SumPoints(pawn, additionsKey, operation);
            try
            {
                using (RuleCallController.Enter(formula))
                    return calculate(luck, additions, adjustment);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"{operation}: пешка {pawn.Id}, параметр «{ExampleParameterKeys.Luck}», формула " +
                    $"{formula.GetType().Name} отказала: {exception.Message}", exception);
            }
        }

        /// <summary>Проверка шанса: в бою — броском, в пробе — записью события; контракт — у операции шины</summary>
        internal static bool RollChance(CallMetadata metadata, ExamplePawn target, string indicator, int chance,
            long? amount)
        {
            CheckEvent(metadata, target, indicator, nameof(RollChance));
            var check = CombatMathSettingsController.Get(nameof(RollChance)).ChanceCheck;
            if (chance <= 0)
                return false;
            if (chance >= 100)
                return true;
            if (!ImpactWaveBus.IsPreviewRead)
                return Roll(check, chance);

            Write(metadata, new ChanceEvent(target, indicator, chance, null, amount));
            return false;
        }

        /// <summary>Событие пробы без проверки; контракт — у операции шины</summary>
        internal static void WriteChanceEvent(CallMetadata metadata, ExamplePawn target, string indicator, int chance,
            string buffId, long? amount)
        {
            CheckEvent(metadata, target, indicator, nameof(WriteChanceEvent));
            if (buffId is { Length: 0 })
                throw new ArgumentException($"{nameof(WriteChanceEvent)}: событие «{indicator}» с пустым id баффа.",
                    nameof(buffId));
            if (!ImpactWaveBus.IsPreviewRead)
                throw new InvalidOperationException(
                    $"{nameof(WriteChanceEvent)}: событие «{indicator}» пишется только в пробе, а кадр " +
                    $"«{metadata.CallKind}» — боевой.");
            if (chance > 0)
                Write(metadata, new ChanceEvent(target, indicator, chance, buffId, amount));
        }

        /// <summary>
        /// Вход события не пуст. Проверяется и в бою, где событие не пишется: иначе пропуск нашёлся бы только в пробе.
        /// Метаданные чужого кадра здесь не видны: их отклонит основа при записи, в бою они ни на что не влияют
        /// </summary>
        private static void CheckEvent(CallMetadata metadata, ExamplePawn target, string indicator, string operation)
        {
            if (metadata == null)
                throw new ArgumentNullException(nameof(metadata), $"{operation}: метаданные кадра не заданы.");
            if (target == null)
                throw new ArgumentNullException(nameof(target), $"{operation}: цель не задана.");
            if (string.IsNullOrEmpty(indicator))
                throw new ArgumentException($"{operation}: показатель не задан.", nameof(indicator));
        }

        private static void Write(CallMetadata metadata, ChanceEvent chanceEvent)
        {
            if (!metadata.AddRecord(new[] { ExampleJournalTags.ChanceEvent }, chanceEvent))
                throw new InvalidOperationException(
                    $"Кадр «{metadata.CallKind}»: основа отклонила запись события «{chanceEvent.Indicator}»; причина — в " +
                    "её ошибке в логе.");
        }

        /// <summary>Ровно один бросок боя и ответ правила настроек по нему</summary>
        /// <param name="check">Правило «да» или «нет» по броску</param>
        /// <param name="chance">Шанс от 1 до 99</param>
        private static bool Roll(ChanceCheck check, int chance)
        {
            var requests = 0;
            Exception refusal = null;
            bool answer;
            try
            {
                using (RuleCallController.Enter(check))
                    answer = check.Check(chance, RollOnce);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"{nameof(RollChance)}: шанс {chance}, правило {check.GetType().Name} отказало: " +
                    $"{exception.Message}{RollRefusal(exception)}", exception);
            }

            // Правило могло проглотить исключение броска, поэтому запросы и отказ проверяются и после ответа
            if (requests != 1)
                throw new InvalidOperationException(
                    $"{nameof(RollChance)}: шанс {chance}, правило {check.GetType().Name} запросило бросков: {requests} — " +
                    $"нужен ровно один.{RollRefusal(null)}", refusal);
            if (refusal != null)
                throw new InvalidOperationException(
                    $"{nameof(RollChance)}: шанс {chance}, правило {check.GetType().Name} ответило, хотя бросок отказал: " +
                    refusal.Message, refusal);
            return answer;

            // Причина отказа броска, если сообщение правила её ещё не содержит
            string RollRefusal(Exception reported) =>
                refusal == null || ReferenceEquals(refusal, reported) ? string.Empty : $" Бросок отказал: {refusal.Message}";

            byte RollOnce(byte[] input)
            {
                requests++;
                if (requests > 1)
                    throw new InvalidOperationException("Правило просит второй бросок — нужен ровно один.", refusal);
                try
                {
                    return BattleBus.Roll(input);
                }
                catch (Exception exception)
                {
                    refusal = exception;
                    throw;
                }
            }
        }
    }
}
