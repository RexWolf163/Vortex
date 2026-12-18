using System;
using System.Collections.Generic;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Отложенные изменения первичного значения одного поля одной цели в одном кадре: вклады и коррекции в порядке
    /// поступления и признак «запечатан». Только состояние: сведение и округление — итерация 5. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Инвариант модели (И-П2): запечатанный накопитель не принимает ни вкладов, ни коррекций.
    /// </remarks>
    public sealed class FieldAccumulator
    {
        private bool _sealed;

        /// <summary>
        /// Накопитель поля цели
        /// </summary>
        /// <param name="field">Поле-адресат</param>
        /// <param name="target">Цель — модель, которой принадлежит поле</param>
        internal FieldAccumulator(ParameterField field, object target)
        {
            Field = field;
            Target = target;
        }

        /// <summary>Поле-адресат</summary>
        public ParameterField Field { get; }

        /// <summary>Цель — модель, которой принадлежит поле</summary>
        public object Target { get; }

        /// <summary>Накопитель запечатан: изменения больше не принимаются</summary>
        public bool IsSealed => _sealed;

        /// <summary>Вклады в порядке поступления; пополняются только через <see cref="AddContribution"/></summary>
        private List<Contribution> Contributions { get; } = new();

        /// <summary>Коррекции в порядке поступления; пополняются только через <see cref="AddCorrection"/></summary>
        private List<Correction> Corrections { get; } = new();

        /// <summary>Число вкладов</summary>
        public int ContributionCount => Contributions.Count;

        /// <summary>Вклад по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public Contribution GetContribution(int index) => Contributions[index];

        /// <summary>Число коррекций</summary>
        public int CorrectionCount => Corrections.Count;

        /// <summary>Коррекция по порядковому номеру</summary>
        /// <param name="index">Номер от 0</param>
        public Correction GetCorrection(int index) => Corrections[index];

        /// <summary>Запечатать накопитель</summary>
        internal void Seal() => _sealed = true;

        /// <summary>
        /// Добавить вклад
        /// </summary>
        /// <exception cref="InvalidOperationException">Накопитель запечатан</exception>
        internal void AddContribution(in Contribution contribution)
        {
            RequireOpen();
            Contributions.Add(contribution);
        }

        /// <summary>
        /// Добавить коррекцию
        /// </summary>
        /// <exception cref="InvalidOperationException">Накопитель запечатан</exception>
        internal void AddCorrection(in Correction correction)
        {
            RequireOpen();
            Corrections.Add(correction);
        }

        private void RequireOpen()
        {
            if (IsSealed)
                throw new InvalidOperationException("Накопитель поля запечатан — изменения не принимаются.");
        }
    }
}
