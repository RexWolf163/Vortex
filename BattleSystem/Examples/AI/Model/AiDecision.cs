using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Решение ИИ: применить способность к целям или закончить ход. Верно только сейчас, в сохранение не входит.
    /// </summary>
    public sealed class AiDecision
    {
        private AiDecision(TraitInstance ability, IReadOnlyList<ExamplePawn> targets, string endReason)
        {
            Ability = ability;
            Targets = targets;
            EndReason = endReason;
        }

        /// <summary>Способность; null — закончить ход</summary>
        public TraitInstance Ability { get; }

        /// <summary>Выбранные цели способности; пусто — она цели не выбирает или решено закончить ход</summary>
        public IReadOnlyList<ExamplePawn> Targets { get; }

        /// <summary>Почему ход закончен — для лога; null — выбрана способность</summary>
        public string EndReason { get; }

        /// <summary>Применить способность к целям пробы</summary>
        /// <param name="trial">Проба с ответом «можно»</param>
        /// <exception cref="ArgumentNullException">Пробы нет</exception>
        /// <exception cref="ArgumentException">Проба ответила «нельзя»</exception>
        public static AiDecision Use(AbilityTrial trial)
        {
            if (trial == null)
                throw new ArgumentNullException(nameof(trial));
            if (!trial.Answer.IsAllowed)
                throw new ArgumentException($"Решение ИИ: применять {trial.Ability} к этим целям нельзя.", nameof(trial));
            return new AiDecision(trial.Ability, trial.SelectedTargets, null);
        }

        /// <summary>Закончить ход</summary>
        /// <param name="reason">Почему — для лога</param>
        /// <exception cref="ArgumentException">Причина пуста</exception>
        public static AiDecision EndTurn(string reason) => string.IsNullOrEmpty(reason)
            ? throw new ArgumentException("Решение ИИ: у конца хода нет причины.", nameof(reason))
            : new AiDecision(null, new ExamplePawn[0], reason);
    }
}
