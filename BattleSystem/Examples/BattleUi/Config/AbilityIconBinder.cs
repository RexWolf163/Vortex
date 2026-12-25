using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Иконки способностей: id пресета способности → иконки для видов кнопки (обычный, наведение, нажатие, недоступна).
    /// Список переопределяет иконку самой записи. Выдаёт их держатель <c>BattleIconsHandler</c>, в поле которого ассет и
    /// подключается
    /// </summary>
    [CreateAssetMenu(menuName = "BattleGame/Battle Ability Icons")]
    public class AbilityIconBinder : ScriptableObject
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [Serializable]
        public struct Bind
        {
            [SerializeField, DbRecord(typeof(AbilityDefinition), RecordTypes.Singleton), HideLabel]
            private string id;

            [SerializeField, HorizontalGroup("Views"), PreviewField, LabelWidth(50)]
            private Sprite idle;

            [SerializeField, HorizontalGroup("Views"), PreviewField, LabelWidth(50)]
            private Sprite hover;

            [SerializeField, HorizontalGroup("Views"), PreviewField, LabelWidth(50)]
            private Sprite pressed;

            [SerializeField, HorizontalGroup("Views"), PreviewField, LabelWidth(50)]
            private Sprite disabled;

            public string Id => id;

            /// <summary>
            /// Иконки по видам кнопки в порядке: обычный, наведение, нажатие, недоступна. Не заданная иконка вида — обычная
            /// (<see cref="idle"/>)
            /// </summary>
            public Sprite[] Views => new[] { idle, OrIdle(hover), OrIdle(pressed), OrIdle(disabled) };

            private Sprite OrIdle(Sprite view) => view != null ? view : idle;
        }

        private const string FallbackGroup = "Fallback — способность не из списка";
        private const string FallbackViews = FallbackGroup + "/Views";

        /// <summary>
        /// Иконки способности, которой нет в списке и у записи которой иконки нет (виды: обычный, наведение, нажатие,
        /// недоступна); не заданная иконка вида — обычная, ни одна не задана — у такой способности иконок нет
        /// </summary>
        [SerializeField, BoxGroup(FallbackGroup), HorizontalGroup(FallbackViews), PreviewField, LabelText("Idle"),
         LabelWidth(50)]
        private Sprite fallbackIdle;

        [SerializeField, HorizontalGroup(FallbackViews), PreviewField, LabelText("Hover"), LabelWidth(50)]
        private Sprite fallbackHover;

        [SerializeField, HorizontalGroup(FallbackViews), PreviewField, LabelText("Pressed"), LabelWidth(50)]
        private Sprite fallbackPressed;

        [SerializeField, HorizontalGroup(FallbackViews), PreviewField, LabelText("Disabled"), LabelWidth(50)]
        private Sprite fallbackDisabled;

        [SerializeField, PropertySpace(8)] private Bind[] list = new Bind[0];

        public Bind[] List => list;

        /// <summary>
        /// Иконки для способности не из списка по видам кнопки (обычный, наведение, нажатие, недоступна); как в строке
        /// списка, не заданная иконка вида — обычная (<see cref="fallbackIdle"/>). Ни одна не задана — <c>null</c>
        /// </summary>
        public Sprite[] Fallback =>
            fallbackIdle != null || fallbackHover != null || fallbackPressed != null || fallbackDisabled != null
                ? new[]
                {
                    fallbackIdle, OrFallbackIdle(fallbackHover), OrFallbackIdle(fallbackPressed),
                    OrFallbackIdle(fallbackDisabled)
                }
                : null;

        private Sprite OrFallbackIdle(Sprite view) => view != null ? view : fallbackIdle;

#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка для Data Tests: повтор способности в списке и строка на удалённую запись
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() =>
            IconBinderSelfCheck.Check<AbilityDefinition>(list.Select(bind => bind.Id), nameof(list));
#endif
    }
}
