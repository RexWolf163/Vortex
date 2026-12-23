using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Реакция черты — логика слота с ролью реакции, в том числе реакции сверки новичка у баффа: объявленные виды кадра
    /// (данные пресета) и закрытый шаг реакции основы, который отбирает кадр по виду и передаёт его абстрактному шагу
    /// <see cref="React"/>. Пустой список видов — кадр любого вида. Решение реакции — у конкретного наследника.
    /// </summary>
    /// <remarks>
    /// Держатель — пресет черты (список реакций) и пресет баффа (список сверки); исполнитель — обёртка реакции основы в
    /// ImpactWave, только у черты в статусе «действует». Изменяемого состояния и инициализации у логики нет. Реакция
    /// сверки сама отличает новичка на своей пешке — по фактической цели корневого кадра наложения в метаданных.
    /// </remarks>
    [Serializable]
    public abstract partial class TraitReaction : SlotLogic
    {
        [SerializeField, ValueDropdown("@FrameKindOptions()", IsUniqueList = true), Tooltip("Виды кадра, на которые отвечает реакция, — из каталога видов в настройках основы. " +
                                 "Пусто — кадр любого вида.")]
        private List<string> frameKinds = new();

        /// <summary>Виды кадра, на которые отвечает реакция; пусто — любой вид. Сравнение порядковое</summary>
        public IReadOnlyList<string> FrameKinds => frameKinds;

        /// <summary>Шаг реакции основы: кадр объявленного вида передаётся в <see cref="React"/>, прочие — пропускаются</summary>
        /// <param name="context">Вход реакции</param>
        protected sealed override void ExecuteReaction(in ReactionContext context)
        {
            if (AnswersFrame(context.Metadata.CallKind))
                React(in context);
        }

        /// <summary>Решение реакции на кадр объявленного вида</summary>
        /// <param name="context">Вход реакции основы</param>
        protected abstract void React(in ReactionContext context);

        /// <summary>Реакция отвечает на кадр этого вида: список пуст или вид в нём</summary>
        /// <param name="callKind">Вид обращения кадра</param>
        private bool AnswersFrame(string callKind)
        {
            if (frameKinds.Count == 0)
                return true;
            foreach (var kind in frameKinds)
                if (string.Equals(kind, callKind, StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
