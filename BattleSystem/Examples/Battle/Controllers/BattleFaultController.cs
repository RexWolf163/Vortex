using System;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Правила причины остановки боя: сборка причины (источник, непустой текст, исключение, этап), первая причина
    /// остаётся — повторная пишется в лог; в «выключен» «Отказа» нет, кроме непригодного снимка (битая строка или
    /// неготовые слоты при старте из строки, битый снимок из сохранения). Переход выполняет машина состояний.
    /// </summary>
    /// <remarks>
    /// Переход в «Отказ» — сигнал машины: во время шага боя или рассылки событий боя он ждёт их конца в общей очереди,
    /// поэтому причины применяются в порядке поступления, и первой остаётся первая.
    /// </remarks>
    internal static class BattleFaultController
    {
        private const string FallbackText = "причина не указана";

        /// <summary>
        /// Перевести бой в «Отказ». В «Отказе» — причина не меняется, вторая пишется в лог; в «выключен» — не
        /// выполняется, ошибка в лог
        /// </summary>
        /// <param name="source">Источник причины</param>
        /// <param name="text">Текст причины; пустой заменяется запасным</param>
        /// <param name="exception">Исключение; null — нет</param>
        /// <returns>
        /// Причина принята: бой перейдёт в «Отказ» — сразу или, во время шага боя или рассылки, после них; нет — бой
        /// уже в «Отказе» или выключен
        /// </returns>
        internal static bool Fail(BattleFailureSource source, string text, Exception exception)
        {
            if (!CanFail(source, text, exception))
                return false;

            BattleStateMachine.Signal(() => Apply(source, text, exception));
            return true;
        }

        private static void Apply(BattleFailureSource source, string text, Exception exception)
        {
            if (!CanFail(source, text, exception))
                return;

            BattleTools.Error($"Бой уходит в «Отказ» ({source}): {Describe(text, exception)}");
            BattleStateMachine.EnterFaulted(Build(source, text, exception, BattleController.Data.State));
        }

        private static bool CanFail(BattleFailureSource source, string text, Exception exception)
        {
            var state = BattleController.Data.State;
            if (state == BattleState.Faulted)
            {
                BattleTools.Error($"Повторная причина отказа боя не записана ({source}): {Describe(text, exception)}");
                return false;
            }

            if (state != BattleState.Off)
                return true;

            BattleTools.Error($"«Отказ» не выполняется — бой выключен ({source}): {Describe(text, exception)}");
            return false;
        }

        /// <summary>
        /// Сбой ImpactWave: пока бой не выключен — «Отказ» с причиной сбоя; в «выключен» «Отказа» нет, но сбой расчёта,
        /// оставшегося от выключенного боя, снимается
        /// </summary>
        /// <param name="cause">Причина сбоя ImpactWave</param>
        internal static void FailFromImpactWave(Exception cause)
        {
            if (BattleController.Data.State != BattleState.Off)
                Fail(BattleFailureSource.ImpactWaveFault, "ImpactWave вошёл в сбой", cause);
            else
                BattleStateMachine.ResetFaultAfterOff();
        }

        /// <summary>
        /// «Отказ» из «выключен» — только для непригодного снимка: битый снимок из сохранения, битая строка или
        /// неготовые слоты при старте из строки
        /// </summary>
        /// <param name="source">Источник причины</param>
        /// <param name="text">Текст причины</param>
        internal static void FailFromOff(BattleFailureSource source, string text)
        {
            BattleTools.Error($"Бой уходит в «Отказ» ({source}): {Describe(text, null)}");
            BattleStateMachine.EnterFaultedFromOff(Build(source, text, null, BattleState.Off));
        }

        private static BattleFailureReason Build(BattleFailureSource source, string text, Exception exception,
            BattleState state) =>
            new(source, string.IsNullOrWhiteSpace(text) ? FallbackText : text, exception, state);

        private static string Describe(string text, Exception exception) =>
            exception == null ? text : $"{text}\n{exception}";
    }
}
