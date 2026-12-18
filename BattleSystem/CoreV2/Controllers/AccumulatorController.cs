using System;
using Vortex.BattleSystem.CoreV2.Model;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции записи накопителя поля: создание для пары «поле, цель», приём вклада и коррекции (пустые структуры
    /// отклоняются, отклонение О-50), запечатывание. Запечатанный накопитель изменений не принимает (И-П2 — инвариант
    /// модели).
    /// </summary>
    /// <remarks>
    /// Поиска накопителя в кадре, подстановки автора и сведения здесь нет — это операции кадра и правила сведения.
    /// Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class AccumulatorController
    {
        /// <summary>
        /// Создать накопитель поля цели
        /// </summary>
        /// <param name="field">Поле-адресат</param>
        /// <param name="target">Цель — модель, которой принадлежит поле</param>
        /// <exception cref="ArgumentNullException">Поле или цель — null</exception>
        internal static FieldAccumulator Create(ParameterField field, object target)
        {
            if (field == null)
                throw new ArgumentNullException(nameof(field));
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            return new FieldAccumulator(field, target);
        }

        /// <summary>
        /// Принять вклад
        /// </summary>
        /// <param name="acc">Накопитель</param>
        /// <param name="contribution">Вклад</param>
        /// <exception cref="ArgumentException">Пустой вклад (<c>default</c>)</exception>
        /// <exception cref="InvalidOperationException">Накопитель запечатан</exception>
        internal static void Accept(this FieldAccumulator acc, in Contribution contribution)
        {
            if (contribution.Tag == null)
                throw new ArgumentException("Пустой вклад (default) — метка не задана.", nameof(contribution));
            acc.AddContribution(contribution);
        }

        /// <summary>
        /// Принять коррекцию
        /// </summary>
        /// <param name="acc">Накопитель</param>
        /// <param name="correction">Коррекция</param>
        /// <exception cref="ArgumentException">Пустая коррекция (<c>default</c>)</exception>
        /// <exception cref="InvalidOperationException">Накопитель запечатан</exception>
        internal static void Accept(this FieldAccumulator acc, in Correction correction)
        {
            if (!correction.AllTags && correction.Tag == null)
                throw new ArgumentException("Пустая коррекция (default) — адресат не задан.", nameof(correction));
            acc.AddCorrection(correction);
        }

        /// <summary>
        /// Запечатать накопитель — изменения больше не принимаются
        /// </summary>
        /// <param name="acc">Накопитель</param>
        /// <exception cref="InvalidOperationException">Накопитель уже запечатан</exception>
        internal static void SealAccumulator(this FieldAccumulator acc)
        {
            if (acc.IsSealed)
                throw new InvalidOperationException("Накопитель поля уже запечатан.");
            acc.Seal();
        }
    }
}
