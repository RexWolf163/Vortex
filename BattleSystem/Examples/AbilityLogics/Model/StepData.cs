using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Данные корня шага применения — удара, поддержки или завершения: номер удара, цели применения с долями случайных
    /// видов и сводка прошлых ударов. Итога самого шага здесь нет.
    /// </summary>
    public sealed class StepData
    {
        private StepData(int hitNumber, TargetsByKind targets, IReadOnlyList<RandomShare> shares,
            IReadOnlyList<HitSummaryRow> summary)
        {
            HitNumber = hitNumber;
            Targets = targets ?? throw new ArgumentNullException(nameof(targets));
            if (shares == null)
                throw new ArgumentNullException(nameof(shares));
            if (summary == null)
                throw new ArgumentNullException(nameof(summary));
            RandomShares = new ReadOnlyCollection<RandomShare>(new List<RandomShare>(shares));
            var copy = new List<HitSummaryRow>(summary.Count);
            foreach (var row in summary)
            {
                if (row == null)
                    throw new ArgumentException("Данные шага: пустая строка сводки.", nameof(summary));
                if (hitNumber > 0 && row.HitNumber >= hitNumber)
                    throw new ArgumentException(
                        $"Данные удара {hitNumber}: в сводке прошлых ударов есть удар {row.HitNumber}.", nameof(summary));
                copy.Add(row);
            }

            Summary = new ReadOnlyCollection<HitSummaryRow>(copy);
        }

        /// <summary>Шаг-удар</summary>
        /// <param name="hitNumber">Номер удара, с 1</param>
        /// <param name="targets">Цели применения</param>
        /// <param name="shares">Доли случайных видов; копируются</param>
        /// <param name="summary">Сводка прошлых ударов; копируется</param>
        /// <exception cref="ArgumentOutOfRangeException">Номер меньше 1</exception>
        /// <exception cref="ArgumentNullException">Нет целей, долей или сводки</exception>
        /// <exception cref="ArgumentException">Пустая строка сводки или строка этого либо будущего удара</exception>
        internal static StepData Hit(int hitNumber, TargetsByKind targets, IReadOnlyList<RandomShare> shares,
            IReadOnlyList<HitSummaryRow> summary) =>
            hitNumber >= 1
                ? new StepData(hitNumber, targets, shares, summary)
                : throw new ArgumentOutOfRangeException(nameof(hitNumber), hitNumber, "Номер удара меньше 1.");

        /// <summary>Шаг после ударов: поддержка или завершение</summary>
        /// <param name="targets">Цели применения</param>
        /// <param name="shares">Доли случайных видов; копируются</param>
        /// <param name="summary">Сводка всех ударов; копируется</param>
        /// <exception cref="ArgumentNullException">Нет целей, долей или сводки</exception>
        /// <exception cref="ArgumentException">Пустая строка сводки</exception>
        internal static StepData AfterHits(TargetsByKind targets, IReadOnlyList<RandomShare> shares,
            IReadOnlyList<HitSummaryRow> summary) => new(0, targets, shares, summary);

        /// <summary>Шаг — удар; иначе поддержка или завершение</summary>
        public bool IsHit => HitNumber > 0;

        /// <summary>Номер удара, с 1; у шага после ударов — 0</summary>
        public int HitNumber { get; }

        /// <summary>Цели применения по видам, вместе со случайными; в пробе случайные — все возможные</summary>
        public TargetsByKind Targets { get; }

        /// <summary>
        /// Доли случайных видов, у которых бой возьмёт не всех возможных. Только в пробе; в бою — пусто. Вида нет в
        /// списке — его цели учитываются целиком
        /// </summary>
        public IReadOnlyList<RandomShare> RandomShares { get; }

        /// <summary>Итоги прошлых ударов по порядку; ударов не было — пусто</summary>
        public IReadOnlyList<HitSummaryRow> Summary { get; }
    }
}
