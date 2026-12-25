using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.Choreography.Handlers;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Тюнинг целей эффекта: на объекте эффекта слоя хореографии («vfx…»). При запуске эффекта (хореограф включил слой)
    /// заявленные точки целей (<see cref="PawnTargetPointSource"/>, кости <c>target_N</c>) размещаются заново — каждая
    /// по своему правилу (<see cref="ITargetPlacement"/>). Размещение держится до следующего применения бойца или
    /// следующего тюнинга той же точки.
    /// <list type="bullet">
    /// <item>Действие мгновенное: этап точки не держит, при выключении слоя ничего не возвращает.</item>
    /// <item>Одну точку в рамках одного скила должен размещать один эффект: второй эффект переразместит её посреди
    /// удара — кость прыгнет (проверка — в фабрике пешек и здесь, в пределах компонента).</item>
    /// <item>Точка или правило не заданы — ошибка в лог один раз, остальные правила работают.</item>
    /// </list>
    /// </summary>
    public class VfxTargetTuning : ChoreographyStageItem
    {
        /// <summary>
        /// Правило размещения одной точки цели
        /// </summary>
        [Serializable]
        public sealed class Rule
        {
            [SerializeField, Tooltip("Точка цели (кость target_N), которую эффект размещает при запуске.")]
            private PawnTargetPointSource target;

            [SerializeReference, Tooltip("Правило размещения: сдвиг от точки цели, единицы канвы.")]
            private ITargetPlacement placement = new EllipsePlacement();

            public Rule()
            {
            }

            public Rule(PawnTargetPointSource target, ITargetPlacement placement)
            {
                this.target = target;
                this.placement = placement;
            }

            /// <summary>Размещаемая точка цели</summary>
            public PawnTargetPointSource Target => target;

            /// <summary>Правило размещения</summary>
            public ITargetPlacement Placement => placement;
        }

        [SerializeField, ListDrawerSettings(DraggableItems = true)]
        [InfoBox("Одна точка заявлена дважды — сработает последнее правило.", InfoMessageType.Warning,
            nameof(HasDuplicates))]
        private List<Rule> rules = new List<Rule>();

        /// <summary>Ошибка настройки уже в логе</summary>
        private bool _logged;

        /// <summary>Правила размещения по порядку</summary>
        public IReadOnlyList<Rule> Rules => rules;

        protected override bool CanHoldStage => false;

        protected override void Begin()
        {
            foreach (var rule in rules)
            {
                if (rule?.Target == null || rule.Placement == null)
                {
                    LogOnce("правило без точки цели или без размещения");
                    continue;
                }

                rule.Target.Place(rule.Placement);
            }
        }

        protected override void End()
        {
        }

        private bool HasDuplicates() =>
            rules.Where(r => r?.Target != null).GroupBy(r => r.Target).Any(g => g.Count() > 1);

        private void LogOnce(string reason)
        {
            if (_logged)
                return;
            _logged = true;
            Debug.LogError($"[VfxTargetTuning] «{name}»: {reason}.", this);
        }
    }
}
