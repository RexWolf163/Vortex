using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Ответ стратегии проверки запуска: «нет» с ключом причины или «да» с допустимыми целями. Значение по умолчанию —
    /// ответ не задан: это не «да» и не «нет», а ошибка контракта стратегии, которую отклоняет исполнитель.
    /// </summary>
    public readonly struct LaunchCheckAnswer
    {
        private LaunchCheckAnswer(bool isAllowed, string reasonKey, IReadOnlyList<BasePawn> allowedTargets)
        {
            IsAllowed = isAllowed;
            ReasonKey = reasonKey;
            AllowedTargets = allowedTargets;
        }

        /// <summary>«Да»: запуск возможен на допустимые цели</summary>
        /// <param name="allowedTargets">Допустимые цели — подмножество кандидатов; может быть пустым</param>
        /// <exception cref="ArgumentNullException">Нет списка целей</exception>
        /// <exception cref="ArgumentException">Пустой элемент в списке целей</exception>
        public static LaunchCheckAnswer Allowed(IReadOnlyList<BasePawn> allowedTargets) =>
            new(true, null, PawnLists.CopyNonNull(allowedTargets, nameof(allowedTargets),
                "Пустой элемент в допустимых целях ответа проверки запуска."));

        /// <summary>«Нет»: запуск невозможен по причине</summary>
        /// <remarks>
        /// Пустой ключ не бросает исключения внутри стратегии: это нарушение контракта, которое разбирает исполнитель —
        /// ошибка в лог и отклонение с ключом <see cref="LaunchRejectReasons.CheckContractViolation"/>, как у незаданного
        /// ответа (null неотличим от незаданного ответа)
        /// </remarks>
        /// <param name="reasonKey">Ключ причины — непрозрачный, непустой</param>
        public static LaunchCheckAnswer Denied(string reasonKey) => new LaunchCheckAnswer(false, reasonKey, null);

        /// <summary>Ответ «да»</summary>
        public bool IsAllowed { get; }

        /// <summary>Ключ причины ответа «нет» (пустой — нарушение контракта); у «да» и у незаданного ответа — null</summary>
        public string ReasonKey { get; }

        /// <summary>Допустимые цели ответа «да»; у «нет» и у незаданного ответа — null</summary>
        public IReadOnlyList<BasePawn> AllowedTargets { get; }

        /// <summary>Ответ задан: «да» или «нет» с причиной. Значение по умолчанию — не задан</summary>
        public bool IsDefined => IsAllowed || !string.IsNullOrEmpty(ReasonKey);
    }
}
