using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Unity.DatabaseSystem.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Иконки бойцов: запись персонажа → иконка. Список переопределяет иконку самой записи. Выдаёт их держатель
    /// <c>BattleIconsHandler</c>, в поле которого ассет и подключается
    /// </summary>
    [CreateAssetMenu(menuName = "BattleGame/Battle Fighter Icons")]
    public class FighterIconBinder : ScriptableObject
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [Serializable]
        public struct Bind
        {
            [SerializeField, DbRecord(typeof(ExampleCharacterDefinition)), HorizontalGroup, HideLabel]
            private string id;

            [SerializeField, HorizontalGroup(60), PreviewField, HideLabel]
            private Sprite icon;

            public string Id => id;

            public Sprite Icon => icon;
        }

        /// <summary>
        /// Иконка бойца, которого нет в списке и у записи которого нет своей; не задана — у такого бойца иконки нет
        /// </summary>
        [SerializeField, BoxGroup("Fallback — своей иконки нет"), PreviewField, LabelText("Icon"), LabelWidth(50)]
        private Sprite fallback;

        [SerializeField, PropertySpace(8)] private Bind[] list = new Bind[0];

        public Bind[] List => list;

        /// <summary>
        /// Запасная иконка; не задана — <c>null</c>
        /// </summary>
        public Sprite Fallback => fallback;

#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка для Data Tests: повтор персонажа в списке и строка на удалённую запись
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() =>
            IconBinderSelfCheck.Check<ExampleCharacterDefinition>(list.Select(bind => bind.Id), nameof(list));
#endif
    }
}
