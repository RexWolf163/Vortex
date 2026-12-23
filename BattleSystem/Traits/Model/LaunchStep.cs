using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Ответ плана запуска: «конец» или шаг — вид обращения, фактические цели и данные исполнителя корня шага. Значение
    /// по умолчанию — ни шаг, ни конец: ошибка контракта плана, которую отклоняет исполнитель. Резерв вида и
    /// принадлежность целей доступным пешкам проверяет основа при постановке корня.
    /// </summary>
    public readonly struct LaunchStep
    {
        private LaunchStep(bool isEnd, string callKind, IReadOnlyList<BasePawn> actualTargets, object executorData)
        {
            IsEnd = isEnd;
            CallKind = callKind;
            ActualTargets = actualTargets;
            ExecutorData = executorData;
        }

        /// <summary>«Конец»: шагов больше нет</summary>
        public static LaunchStep End() => new(true, null, null, null);

        /// <summary>Шаг запуска</summary>
        /// <param name="callKind">Вид обращения корня шага; непустой</param>
        /// <param name="actualTargets">Фактические цели корня шага</param>
        /// <param name="executorData">Данные исполнителя корня шага; непрозрачны, могут отсутствовать</param>
        /// <exception cref="ArgumentException">Пустой вид обращения или пустой элемент в целях</exception>
        /// <exception cref="ArgumentNullException">Нет списка целей</exception>
        public static LaunchStep Step(string callKind, IReadOnlyList<BasePawn> actualTargets, object executorData)
        {
            if (string.IsNullOrEmpty(callKind))
                throw new ArgumentException("Шаг плана запуска без вида обращения.", nameof(callKind));
            return new LaunchStep(false, callKind, PawnLists.CopyNonNull(actualTargets, nameof(actualTargets),
                "Пустой элемент в фактических целях шага плана запуска."), executorData);
        }

        /// <summary>Ответ «конец»</summary>
        public bool IsEnd { get; }

        /// <summary>Ответ «шаг»</summary>
        public bool IsStep => CallKind != null;

        /// <summary>Вид обращения корня шага; у «конца» и у незаданного ответа — null</summary>
        public string CallKind { get; }

        /// <summary>Фактические цели корня шага; у «конца» и у незаданного ответа — null</summary>
        public IReadOnlyList<BasePawn> ActualTargets { get; }

        /// <summary>Данные исполнителя корня шага; непрозрачны</summary>
        public object ExecutorData { get; }

        /// <summary>Ответ задан: шаг или конец. Значение по умолчанию — не задан</summary>
        public bool IsDefined => IsEnd || IsStep;
    }
}
