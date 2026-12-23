using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Правила настроек, которые сейчас считают. Правило, до которого дошёл вызов из него самого, — отказ исключением:
    /// без него бесконечная рекурсия уронила бы процесс.
    /// </summary>
    /// <remarks>
    /// Отказ только на повторном входе в то же правило: операция, вызванная во время расчёта и до этого правила не
    /// дошедшая, конечна.
    /// </remarks>
    internal static class RuleCallController
    {
        private static readonly List<CombatRule> Running = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => Running.Clear();

        /// <summary>Отметить правило считающим на время его вызова</summary>
        /// <param name="rule">Вызываемое правило</param>
        /// <returns>Область вызова: при выходе отметка снимается</returns>
        /// <exception cref="InvalidOperationException">Правило уже считает — оно вызвало само себя</exception>
        internal static CallScope Enter(CombatRule rule)
        {
            foreach (var running in Running)
                if (ReferenceEquals(running, rule))
                    throw new InvalidOperationException(
                        $"Правило {rule.GetType().Name} вызвало само себя через операцию {nameof(Bus.CombatMathBus)} — " +
                        "бесконечная рекурсия. Операции математики боя из правила не вызывают.");

            Running.Add(rule);
            return new CallScope();
        }

        /// <summary>Область вызова правила: при выходе снимает отметку последнего вошедшего</summary>
        internal readonly struct CallScope : IDisposable
        {
            public void Dispose() => Running.RemoveAt(Running.Count - 1);
        }
    }
}
